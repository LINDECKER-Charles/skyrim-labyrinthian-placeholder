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

; The eight busts that hold our words while the player is there, and the same for Konahrik.
dunLabyrinthianMaskBustSCRIPT[] Speakers
Bool MasterSpeaks

; What each of the nine said before.
Message[] Theirs

Bool Inside
Bool WasTaken

Event OnInit()
	Speakers = new dunLabyrinthianMaskBustSCRIPT[8]
	Theirs = new Message[9]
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
	Bool Same = Here && Here == akWhere.GetParentCell() && akWhat.GetDistance(akWhere) < 0.1
	Same = Same && Near(akWhat.GetAngleX(), akWhere.GetAngleX()) && Near(akWhat.GetAngleY(), akWhere.GetAngleY()) && Near(akWhat.GetAngleZ(), akWhere.GetAngleZ())
	If !Same
		akWhat.MoveTo(akWhere)
	EndIf
EndFunction

Bool Function Near(Float afOne, Float afOther)
	Return Math.abs(afOne - afOther) < 0.1
EndFunction

Function Watch()
	RegisterForSingleUpdate(0.1)
EndFunction

; The player leaves: from here on, the busts hold nothing of ours.
Function Leave()
	Inside = False
	TakeHintsBack()
EndFunction

Event OnUpdate()
	Cell Sanctuary = Watcher.GetParentCell()
	Inside = Sanctuary && Sanctuary.IsAttached()
	If !Inside
		TakeHintsBack()
		Return
	EndIf
	ShowGlasses()
	If ShowHints.GetValue() != 0.0
		LendHints()
	Else
		TakeHintsBack()
	EndIf
	RegisterForSingleUpdate(Interval)
EndEvent

Function ShowGlasses()
	; The game opens the altar, then places his mask: a look between the two must not show his glass.
	Bool Taken = Master && Master.hasBeenUnlocked && !Master.placed
	Int Index = 0
	While Index < Konahrik
		Show(Glasses[Index], IsMissing(Index) && !Busts[Index].IsDisabled())
		Index += 1
	EndWhile
	Show(Glasses[Konahrik], Taken && WasTaken && !Busts[Konahrik].IsDisabled())
	WasTaken = Taken
EndFunction

Function Show(ObjectReference akGlass, Bool abShown)
	If abShown && akGlass.IsDisabled()
		akGlass.EnableNoWait()
	ElseIf !abShown && akGlass.IsEnabled()
		akGlass.DisableNoWait()
	EndIf
EndFunction

; One of the eight. Konahrik stays shut inside the head of the altar until they open it: he has a rule of his own.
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
	Return False
EndFunction

; A bust speaks by itself, and only when the player does not carry its mask. It gets our words for it, and nothing else in it changes: the game alone decides what
; a click does.
Function LendHints()
	Int Index = Speakers.Length
	While Index > 0 && Inside
		Index -= 1
		If !Speakers[Index]
			dunLabyrinthianMaskBustSCRIPT Bust = FindBust(Index)
			If Bust
				Theirs[Index] = Foreign(Bust.defaultLackTheItemMSG)
				Speakers[Index] = Bust
			EndIf
		EndIf
		If Speakers[Index] && Inside
			Speakers[Index].defaultLackTheItemMSG = Words(Index)
		EndIf
	EndWhile
	If Master && Inside
		If !MasterSpeaks
			Theirs[Konahrik] = Foreign(Master.defaultLackTheItemMSG)
			MasterSpeaks = True
		EndIf
		Master.defaultLackTheItemMSG = Words(Konahrik)
	EndIf
EndFunction

; Words of ours that a bust could not give back in time are nobody's: kept as its own, they would never leave it.
Message Function Foreign(Message akSaid)
	If akSaid == AlreadyFound || Hints.Find(akSaid) >= 0
		Return None
	EndIf
	Return akSaid
EndFunction

Message Function Words(Int aiIndex)
	If Master && Master.hasBeenUnlocked
		Return AlreadyFound
	EndIf
	Return Hints[aiIndex]
EndFunction

; The one the base game placed or, if another mod replaced it, the one that stands there now.
dunLabyrinthianMaskBustSCRIPT Function FindBust(Int aiIndex)
	dunLabyrinthianMaskBustSCRIPT Bust = Game.GetForm(TriggerIds[aiIndex]) as dunLabyrinthianMaskBustSCRIPT
	If !Serves(Bust, aiIndex)
		Bust = Game.FindClosestReferenceOfTypeFromRef(Triggers[aiIndex], Busts[aiIndex], 200.0) as dunLabyrinthianMaskBustSCRIPT
	EndIf
	If Serves(Bust, aiIndex)
		Return Bust
	EndIf
	Return None
EndFunction

Bool Function Serves(dunLabyrinthianMaskBustSCRIPT akBust, Int aiIndex)
	Return akBust && akBust.myIndex == aiIndex + 1 && !akBust.IsDisabled()
EndFunction

Function TakeHintsBack()
	Int Index = Speakers.Length
	While Index > 0
		Index -= 1
		dunLabyrinthianMaskBustSCRIPT Bust = Speakers[Index]
		If Bust
			Speakers[Index] = None
			Bust.defaultLackTheItemMSG = Before(Index)
		EndIf
	EndWhile
	If Master && MasterSpeaks
		MasterSpeaks = False
		Master.defaultLackTheItemMSG = Before(Konahrik)
	EndIf
EndFunction

; Nothing is known of it: the bust says what it does in the base game.
Message Function Before(Int aiIndex)
	If Theirs[aiIndex]
		Return Theirs[aiIndex]
	EndIf
	Return GameMessage
EndFunction
