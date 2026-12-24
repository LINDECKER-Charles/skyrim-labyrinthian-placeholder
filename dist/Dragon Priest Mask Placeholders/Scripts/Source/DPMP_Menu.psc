ScriptName DPMP_Menu Extends SKI_ConfigBase
{Page of the mod in the menu of SkyUI. Without SkyUI this script does not load, and the rest of the mod never calls it: the global can be set from the console.}

GlobalVariable Property ShowHints Auto

Event OnConfigInit()
	ModName = "Dragon Priest Masks"
EndEvent

Event OnPageReset(String asPage)
	SetCursorFillMode(TOP_TO_BOTTOM)
	AddToggleOptionST("Hints", "Show the hints", AreHintsShown())
EndEvent

Bool Function AreHintsShown()
	Return ShowHints.GetValue() != 0.0
EndFunction

Function SetHints(Bool abShown)
	ShowHints.SetValue(abShown as Float)
	SetToggleOptionValueST(abShown)
EndFunction

State Hints
	Event OnSelectST()
		SetHints(!AreHintsShown())
	EndEvent

	Event OnDefaultST()
		SetHints(True)
	EndEvent

	Event OnHighlightST()
		SetInfoText("On: a bust without its mask tells whose it is, and where to look for it.\nOff: it only tells that you lack the item, as in the base game.")
	EndEvent
EndState
