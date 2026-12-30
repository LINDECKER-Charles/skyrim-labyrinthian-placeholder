"""Blender side of the film: assembles the sanctuary, then computes the pictures of its shots.

    blender -b --factory-startup --python scene.py -- WORK OUT [--draft] [--samples N] [--shots a,b] [--check]

The room is the one of tools/visuals/sanctuary.py, the shots are those of film.py. One file for each picture of the film: a
picture that is already there is not computed again, so that a stopped run goes on where it was. --check goes through every
picture and computes none. The exit code is PAUSED when the game starts: it needs the whole machine.
"""
import argparse
import os
import subprocess
import sys
import time
from math import pi, sin
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE.parent / "visuals")]

import bpy  # noqa: E402
from mathutils import Vector, noise  # noqa: E402

import film  # noqa: E402
import sanctuary  # noqa: E402
from sanctuary import UNIT  # noqa: E402

GAP = 1000  # Blender frames between two shots: the motion blur of one never meets the camera of the other
EDGE = 0.07  # part of a mask that shines while it appears
APART = 0.0003  # metres between a glass and its mask
PAUSED = 4
ICE, GOLD = (0.45, 0.78, 1.0), (1.0, 0.62, 0.2)
KING_IN_VIEW = 1.3  # radians: the head of the altar, nearly open, no longer hides Konahrik


def adder(mat):
    """A function that adds a node to a material: (kind, inputs by position or name, properties) -> node."""
    def add(kind, *values, inputs=None, **properties):
        node = mat.node_tree.nodes.new(f"ShaderNode{kind}")
        for key, value in properties.items():
            setattr(node, key, value)
        for socket, value in [*zip(node.inputs, values), *((node.inputs[k], v) for k, v in (inputs or {}).items())]:
            if isinstance(value, bpy.types.NodeSocket):
                mat.node_tree.links.new(value, socket)
            else:
                socket.default_value = value
        return node
    return add


def rising(mat):
    """A copy of a material that shows only between two heights of its object, with a bright edge at the upper one.

    The object says which: its foot and its height in metres, then "low" and "high", from 0 to 1, and the colour of the edge.
    """
    mat = mat.copy()
    mat.cycles.emission_sampling = "NONE"
    add = adder(mat)

    def maths(operation, *values):
        return add("Math", *values, operation=operation).outputs[0]

    def told(name, output=2):
        return add("Attribute", attribute_type="OBJECT", attribute_name=f"dpmp_{name}").outputs[output]

    out = next(n for n in mat.node_tree.nodes if n.bl_idname == "ShaderNodeOutputMaterial").inputs["Surface"]
    surface, place, tall, high = out.links[0].from_socket, add("NewGeometry").outputs["Position"], told("height"), told("high")
    grain = add("TexNoise", inputs={"Vector": place, "Scale": maths("DIVIDE", 6.0, tall), "Detail": 3.0}).outputs[0]
    up = maths("DIVIDE", maths("SUBTRACT", add("SeparateXYZ", place).outputs[2], told("foot")), tall)
    at = maths("ADD", maths("MULTIPLY", up, 0.8), maths("MULTIPLY", grain, 0.2))
    shown = maths("MULTIPLY", maths("LESS_THAN", at, high), maths("GREATER_THAN", at, told("low")))
    near = maths("MAXIMUM", 0.0, maths("SUBTRACT", 1.0, maths("DIVIDE", maths("SUBTRACT", high, at), EDGE)))
    shine = add("Emission", told("edge", 0), maths("MULTIPLY", maths("POWER", near, 2.0), 4.0)).outputs[0]
    mix = add("MixShader", shown, add("BsdfTransparent").outputs[0], add("AddShader", surface, shine).outputs[0])
    mat.node_tree.links.new(mix.outputs[0], out)
    return mat


def span(obj, low, high):
    """Shows the part of a mask between two levels; nothing changes in Blender when they are the same as before."""
    def bound(level):
        return -10.0 if level <= 0 else 10.0 if level >= 1 else level * (1 + 2 * EDGE) - EDGE

    wanted = (bound(low), bound(high))
    if (obj["dpmp_low"], obj["dpmp_high"]) != wanted or obj.hide_render != (high <= low):
        obj["dpmp_low"], obj["dpmp_high"] = wanted
        obj.hide_render = high <= low
        obj.update_tag()


def swell(obj, by):
    """Moves the skin of an object outwards. Two skins at the same place hide each other: a ray that crosses one misses the other."""
    by /= obj.matrix_world.median_scale
    places = [v.co + v.normal * by for v in obj.data.vertices]
    for vertex, place in zip(obj.data.vertices, places):
        vertex.co = place


def lamp(name, watts=0.0, colour=(1, 1, 1), size=0.05):
    data = bpy.data.lights.new(name, "POINT")
    data.energy, data.color, data.shadow_soft_size = watts, colour, size
    obj = bpy.data.objects.new(name, data)
    bpy.context.scene.collection.objects.link(obj)
    return obj


class Stage:
    """The sanctuary and all that moves in it."""

    def __init__(self, work):
        (self.altar, self.head), self.masks = sanctuary.build(work)
        self.scene = bpy.context.scene
        self.flames = [(o, o.data.energy) for o in self.scene.objects if o.type == "LIGHT" and o.data.color[0] > 1.5 * o.data.color[2]]
        self.middles, self.sparks = {}, {}
        self.prepare_masks()
        self.head.rotation_mode = "QUATERNION"
        self.camera = bpy.data.objects.new("camera", bpy.data.cameras.new("camera"))
        self.camera.data.clip_start, self.camera.data.clip_end = 0.05, 1000
        self.camera.rotation_mode = "QUATERNION"
        self.scene.collection.objects.link(self.camera)
        self.scene.camera = self.camera

    def prepare_masks(self):
        """Lets each mask appear from its chin up. Glass and metal share the same heights: one replaces the other."""
        made = {}
        for name, pair in self.masks.items():
            points = [pair[0].matrix_world @ v.co for v in pair[0].data.vertices]
            foot, top = min(p.z for p in points), max(p.z for p in points)
            self.middles[name] = (sum(points, Vector()) / len(points), top - foot)
            for obj, edge in zip(pair, (ICE, GOLD)):
                obj.data = obj.data.copy()
                for i, mat in enumerate(obj.data.materials):
                    if mat.name not in made:
                        made[mat.name] = rising(mat)
                    obj.data.materials[i] = made[mat.name]
                obj["dpmp_foot"], obj["dpmp_height"], obj["dpmp_edge"] = foot, top - foot, (*edge, 1.0)
                obj["dpmp_low"], obj["dpmp_high"] = -10.0, 10.0
            swell(pair[0], APART)
            self.sparks[name] = lamp(f"spark {name}")

    def film(self, shots):
        """One key for each picture, and one on each side: the motion blur needs to know where the camera and the head go."""
        before = self.head.rotation_quaternion.copy(), None
        for index, shot in shots:
            for i in range(-1, shot.drawn + 1):
                second, frame = i / film.FPS, GAP * index + i
                eye, target, lens = film.camera(shot, second)
                eye, target = Vector(eye) * UNIT, Vector(target) * UNIT
                turn = (target - eye).to_track_quat("-Z", "Y")
                jaw = sanctuary.turned(self.altar, film.head(shot, second)).to_quaternion()
                jaw.make_compatible(before[0])  # the same turn has two signs, and the way from one to the other is a spin
                if before[1]:
                    turn.make_compatible(before[1])
                before = jaw, turn
                self.camera.location, self.camera.rotation_quaternion, self.camera.data.lens = eye, turn, lens
                self.camera.data.dof.focus_distance = film.distance(shot, second) * UNIT if shot.focus else 10.0
                self.head.rotation_quaternion = jaw
                self.camera.keyframe_insert("location", frame=frame)
                self.camera.keyframe_insert("rotation_quaternion", frame=frame)
                self.camera.data.keyframe_insert("lens", frame=frame)
                self.camera.data.dof.keyframe_insert("focus_distance", frame=frame)
                self.head.keyframe_insert("rotation_quaternion", frame=frame)
        for owner in (self.camera, self.camera.data, self.head):
            bags = (b for layer in owner.animation_data.action.layers for strip in layer.strips for b in strip.channelbags)
            for key in (k for bag in bags for curve in bag.fcurves for k in curve.keyframe_points):
                key.interpolation = "LINEAR"

    def open(self, shot):
        """What stays the same during a shot."""
        sanctuary.light(self.scene, shot.lamps, shot.ambient, shot.exposure)
        for obj in self.scene.objects:
            if obj.type == "LIGHT":
                obj.visible_camera = False
        self.camera.data.dof.use_dof, self.camera.data.dof.aperture_fstop = shot.focus is not None, shot.stop

    def pose(self, index, shot, i):
        """Puts the room in the state of a picture of the shot."""
        second = i / film.FPS
        clock = shot.start + second
        self.scene.frame_set(GAP * index + i)
        eye = Vector(film.camera(shot, second)[0]) * UNIT
        for name, (glass, real) in film.masks(shot, second).items():
            pair, (middle, tall), spark = self.masks[name], self.middles[name], self.sparks[name]
            if pair[0] is not pair[1]:
                span(pair[0], real, glass)
            span(pair[1], 0.0, real)
            rise, colour, force = (real, GOLD, 9.0) if 0 < real < 1 else (glass, ICE, 3.0)
            away = 0.12 + 0.6 * tall
            spark.location = middle + (eye - middle).normalized() * away
            spark.data.color, spark.data.energy = colour, force * away ** 2 * sin(pi * rise) if 0 < rise < 1 else 0.0
        for n, (obj, steady) in enumerate(self.flames):
            obj.data.energy = steady * (1 + 0.12 * noise.noise(Vector((clock * 3.1, n * 7.7, 0))) + 0.06 * noise.noise(Vector((clock * 9.0, n * 7.7, 5))))


def quality(scene, draft, samples):
    sanctuary.set_up(scene, draft)
    scene.render.resolution_x, scene.render.resolution_y = film.SIZE
    scene.render.resolution_percentage = 50 if draft else 100
    scene.render.fps = film.FPS
    scene.render.use_motion_blur, scene.render.motion_blur_shutter = True, 0.5
    scene.render.image_settings.file_format, scene.render.image_settings.color_mode = "PNG", "RGB"
    scene.render.image_settings.compression, scene.render.dither_intensity = 30, 1.0
    cycles = scene.cycles
    cycles.samples, cycles.use_adaptive_sampling, cycles.adaptive_threshold = samples, True, 0.1 if draft else 0.02
    cycles.use_animated_seed = True
    cycles.transparent_max_bounces = 64  # twice the usual: a glass and its mask are both there while one replaces the other
    cycles.denoiser, cycles.denoising_use_gpu = "OPENIMAGEDENOISE", True
    cycles.denoising_prefilter = "FAST" if draft else "ACCURATE"


def game_runs():
    return b"skyrimse" in subprocess.run(["tasklist", "/fi", "imagename eq SkyrimSE.exe", "/nh"], capture_output=True).stdout.lower()


def compute(stage, shots, out):
    """Computes the pictures that are not there yet. A picture gets its name once it is whole."""
    out.mkdir(parents=True, exist_ok=True)
    todo = [(index, shot, i) for index, shot in shots for i in range(shot.drawn) if not (out / f"{shot.first + i:04d}.png").exists()]
    print(f"{len(todo)} images à calculer", flush=True)
    opened, start, looked = None, time.time(), 0.0
    for n, (index, shot, i) in enumerate(todo, 1):
        if time.time() - looked > 10:
            looked = time.time()
            if game_runs():
                print("Skyrim tourne : la machine est à lui", flush=True)
                sys.exit(PAUSED)
        if opened is not shot:
            stage.open(shot)
            opened = shot
        stage.pose(index, shot, i)
        partial = out / "partial.png"
        stage.scene.render.filepath = str(partial.resolve())
        bpy.ops.render.render(write_still=True)
        os.replace(partial, out / f"{shot.first + i:04d}.png")
        each = (time.time() - start) / n
        left = round(each * (len(todo) - n) / 60)
        print(f"[{n}/{len(todo)}] {shot.name}, image {shot.first + i:04d} : {each:.1f} s par image, reste {left // 60} h {left % 60:02d}", flush=True)


def plainly(stage, name):
    """What is wrong with a mask that a picture has to show: out of the picture, or behind something."""
    glass, eye = stage.masks[name][0], stage.camera.matrix_world.translation
    box = sanctuary.seen_at(stage.camera, glass)
    if min(box) < 0 or max(box) > 1:
        return f"sort de l'image {box}"
    way = stage.middles[name][0] - eye
    hit, at, _, _, obj, _ = stage.scene.ray_cast(bpy.context.evaluated_depsgraph_get(), eye, way.normalized())
    return f"est derrière {obj.name}" if hit and way.length - (at - eye).length > 0.06 and name not in obj.name else None


def check(stage, shots):
    """Goes through every picture without computing it. Returns what is wrong."""
    wrong = []
    if abs(film.opening(film.OPENING) - sanctuary.HEAD_TURN) > 0.001:
        wrong.append("la tête de l'autel ne s'ouvre pas comme sur les images de tools/visuals")
    for mat in bpy.data.materials:
        for link in mat.node_tree.links if mat.node_tree else ():
            if not link.is_valid:
                wrong.append(f"{mat.name} : lien refusé entre {link.from_node.name} et {link.to_node.name}")
    wrong += [f"texture illisible : {i.filepath}" for i in bpy.data.images if i.source == "FILE" and not i.size[0]]
    camera, scene = stage.camera, stage.scene
    grid = [(x / 8 - 0.5, (y / 4 - 0.5) * 9 / 16) for x in range(9) for y in range(5)]
    for index, shot in shots:
        stage.open(shot)
        nearest, empty = (1e9, "", 0), 0
        for i in range(shot.drawn):
            stage.pose(index, shot, i)
            graph, second = bpy.context.evaluated_depsgraph_get(), i / film.FPS
            eye, turn = camera.matrix_world.translation.copy(), camera.matrix_world.to_3x3()
            for part in (0.25, 0.0):  # the motion blur looks between two pictures
                scene.frame_set(GAP * index + i, subframe=part)
                then = second + part / film.FPS
                off = (camera.matrix_world.translation - Vector(film.camera(shot, then)[0]) * UNIT).length
                if off > 0.002:
                    wrong.append(f"{shot.name} image {i + part} : caméra à {off:.4f} m de sa place")
                aside = stage.head.matrix_world.to_quaternion().rotation_difference(sanctuary.turned(stage.altar, film.head(shot, then)).to_quaternion())
                if min(aside.angle, 2 * pi - aside.angle) > 0.01:
                    wrong.append(f"{shot.name} image {i + part} : tête de l'autel à {aside.angle:.3f} rad de sa place")
            for x, y in grid if i % 5 == 0 else ():
                way = (turn @ Vector((x, y, -camera.data.lens / camera.data.sensor_width))).normalized()
                hit, at, _, _, obj, _ = scene.ray_cast(graph, eye + way * camera.data.clip_start, way)
                empty += not hit
                if hit and (at - eye).length < nearest[0]:
                    nearest = ((at - eye).length, obj.name, i)
            if i in (0, shot.drawn - 1) or i % 10 == 0:
                king = (film.KING,) if film.head(shot, second) > KING_IN_VIEW else ()
                for name in (*shot.seen, *king):
                    why = plainly(stage, name)
                    if why:
                        wrong.append(f"{shot.name} image {i} : {name} {why}")
        for name, start in {**shot.cast, **shot.earned}.items():
            if start + film.RISE > shot.count / film.FPS:
                wrong.append(f"{shot.name} : {name} n'a pas fini d'apparaître à la coupe")
        if nearest[0] < 0.4:
            wrong.append(f"{shot.name} : {nearest[1]} à {nearest[0]:.2f} m de la caméra, image {nearest[2]}")
        share = empty / (len(grid) * len(range(0, shot.drawn, 5)))
        if share > 0.08:
            wrong.append(f"{shot.name} : {share:.0%} de l'image donne sur le vide")
        print(f"{shot.name} : {shot.drawn} images, au plus près {nearest[1]} à {nearest[0]:.2f} m, vide {share:.1%}", flush=True)
    return wrong


def main():
    parser = argparse.ArgumentParser(prog="scene.py")
    parser.add_argument("work", type=Path)
    parser.add_argument("out", type=Path)
    parser.add_argument("--shots", type=lambda v: v.split(","))
    parser.add_argument("--samples", type=int)
    parser.add_argument("--draft", action="store_true")
    parser.add_argument("--check", action="store_true")
    options = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])
    shots = [(n, s) for n, s in enumerate(film.SHOTS, 1) if not options.shots or s.name in options.shots]
    stage = Stage(options.work.resolve())
    quality(stage.scene, options.draft, options.samples or (16 if options.draft else 96))
    stage.film(shots)
    if options.check:
        wrong = check(stage, shots)
        print("\n".join(f"ERREUR {w}" for w in wrong) or "rien à signaler", flush=True)
        sys.exit(1 if wrong else 0)
    compute(stage, shots, options.out.resolve())


if __name__ == "__main__":
    main()
