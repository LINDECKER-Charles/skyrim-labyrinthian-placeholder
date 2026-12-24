ScriptName DPMP_Sanctuary Extends Quest
{Owns the glass masks of Bromjunaar Sanctuary: keeps them in step with the busts while the player is there, and lends the busts our hints.}

dunLabyrinthianUltraMaskBustSCRIPT Property Master Auto
{Konahrik's bust, where the base game writes which masks are in place.}
ObjectReference[] Property Glasses Auto
{One glass mask for each bust: the eight ones by the number the base game gives them, then Konahrik.}
ObjectReference[] Property Busts Auto
{Busts of the base game, in the same order. The glass goes where they stand.}
Activator[] Property Triggers Auto
{What the player activates on each of the eight busts.}
Int[] Property TriggerIds Auto
{The same ones as Skyrim.esm places them. They are not persistent: a property cannot hold them, so they are looked for in game.}
Message[] Property Hints Auto
Message Property AlreadyFound Auto
{Takes the place of the hints once the eight masks have been together.}
Message Property GameMessage Auto
{What the busts say in the base game when the player lacks the mask.}
ObjectReference Property Watcher Auto
{Our marker in the sanctuary: tells when the player comes in.}
GlobalVariable Property ShowHints Auto
{0: the busts say what they say in the base game.}
Quest Property Menu Auto
{Page of the mod in the menu of SkyUI. It does nothing without SkyUI.}

; Seconds between two looks at the busts.
Float Property Interval = 0.5 AutoReadOnly

; Place of Konahrik in the lists.
Int Property Konahrik = 8 AutoReadOnly

; The eight busts that hold our words, while the player is there.
dunLabyrinthianMaskBustSCRIPT[] Speakers

Event OnInit()
	Speakers = new dunLabyrinthianMaskBustSCRIPT[8]
	Settle()
EndEvent

; Everything starts in a room of our own that no player sees, so that the plugin does not edit the sanctuary. Run again after each load: another mod may have moved
; the busts since, and what is already in place stays.
Function Settle()
	Bring(Watcher, Busts[0])
	Int Index = Glasses.Length
	While Index > 0
		Index -= 1
		Bring(Glasses[Index], Busts[Index])
	EndWhile
	Watch()
EndFunction

Function Bring(ObjectReference akWhat, ObjectReference akWhere)
	; A cell out of memory may be told as None: that is not "the same one".
	Cell Here = akWhat.GetParentCell()
	If !Here || Here != akWhere.GetParentCell() || akWhat.GetDistance(akWhere) > 0.1
		akWhat.MoveTo(akWhere)
	EndIf
EndFunction

Function Watch()
	RegisterForSingleUpdate(0.1)
EndFunction

Event OnUpdate()
	Cell Sanctuary = Watcher.GetParentCell()
	If Sanctuary && Sanctuary.IsAttached()
		ShowGlasses()
		LendHints()
		RegisterForSingleUpdate(Interval)
	Else
		TakeHintsBack()
	EndIf
EndEvent

Function ShowGlasses()
	Int Index = 0
	While Index < Glasses.Length
		Show(Glasses[Index], IsMissing(Index))
		Index += 1
	EndWhile
EndFunction

Function Show(ObjectReference akGlass, Bool abShown)
	If abShown && akGlass.IsDisabled()
		akGlass.EnableNoWait()
	ElseIf !abShown && akGlass.IsEnabled()
		akGlass.DisableNoWait()
	EndIf
EndFunction

Bool Function IsMissing(Int aiIndex)
	If !Master
		Return False
	ElseIf aiIndex == 0
		Return !Master.Mask01placed
	ElseIf aiIndex == 1
		Return !Master.Mask02placed
	ElseIf aiIndex == 2
		Return !Master.Mask03placed
	ElseIf aiIndex == 3
		Return !Master.Mask04placed
	ElseIf aiIndex == 4
		Return !Master.Mask05placed
	ElseIf aiIndex == 5
		Return !Master.Mask06placed
	ElseIf aiIndex == 6
		Return !Master.Mask07placed
	ElseIf aiIndex == 7
		Return !Master.Mask08placed
	EndIf
	; Konahrik's bust stays shut inside the head of the altar until the eight masks open it.
	Return Master.hasBeenUnlocked && !Master.placed
EndFunction

; A bust speaks by itself, and only when the player does not carry its mask. It gets our words for it, and nothing else in it changes: the game alone decides what
; a click does.
Function LendHints()
	Int Index = Speakers.Length
	While Index > 0
		Index -= 1
		If !Speakers[Index]
			Speakers[Index] = FindBust(Index)
		EndIf
		If Speakers[Index]
			Speakers[Index].defaultLackTheItemMSG = Words(Index)
		EndIf
	EndWhile
	If Master
		Master.defaultLackTheItemMSG = Words(Konahrik)
	EndIf
EndFunction

Message Function Words(Int aiIndex)
	If ShowHints.GetValue() == 0.0
		Return GameMessage
	ElseIf Master && Master.hasBeenUnlocked
		Return AlreadyFound
	EndIf
	Return Hints[aiIndex]
EndFunction

; The one the base game placed or, if another mod replaced it, the one that stands there now.
dunLabyrinthianMaskBustSCRIPT Function FindBust(Int aiIndex)
	dunLabyrinthianMaskBustSCRIPT Bust = Game.GetForm(TriggerIds[aiIndex]) as dunLabyrinthianMaskBustSCRIPT
	If !Bust
		Bust = Game.FindClosestReferenceOfTypeFromRef(Triggers[aiIndex], Busts[aiIndex], 200.0) as dunLabyrinthianMaskBustSCRIPT
	EndIf
	If Bust && Bust.myIndex == aiIndex + 1
		Return Bust
	EndIf
	Return None
EndFunction

; The player leaves: from here on, the busts hold nothing of ours.
Function TakeHintsBack()
	Int Index = Speakers.Length
	While Index > 0
		Index -= 1
		If Speakers[Index]
			Speakers[Index].defaultLackTheItemMSG = GameMessage
			Speakers[Index] = None
		EndIf
	EndWhile
	If Master
		Master.defaultLackTheItemMSG = GameMessage
	EndIf
EndFunction
