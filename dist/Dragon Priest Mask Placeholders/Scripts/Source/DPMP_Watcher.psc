ScriptName DPMP_Watcher Extends ObjectReference
{Marker in the sanctuary: the player comes in, or leaves.}

DPMP_Sanctuary Property Sanctuary Auto

Event OnCellAttach()
	Sanctuary.Watch()
EndEvent

Event OnCellDetach()
	Sanctuary.TakeHintsBack()
EndEvent
