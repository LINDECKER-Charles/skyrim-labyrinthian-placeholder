ScriptName DPMP_Player Extends ReferenceAlias
{A save is loaded: another mod may have moved the busts, or the player may stand in front of them.}

Event OnPlayerLoadGame()
	DPMP_Sanctuary Sanctuary = GetOwningQuest() as DPMP_Sanctuary
	Sanctuary.Settle()
	; A quest that starts with the game does not always do so in a save made before it existed.
	If !Sanctuary.Menu.IsRunning()
		Sanctuary.Menu.Start()
	EndIf
EndEvent
