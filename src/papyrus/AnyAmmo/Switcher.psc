Scriptname AnyAmmo:Switcher extends Quest
{ Any Ammo - make the gun in your hands fire something else.

  How: every ammo type is an Object Mod that sets the weapon's Override Projectile (plus impact
  effects, sometimes the fire sound, optionally the ammo it consumes). The mods use attach point
  NONE, which the engine accepts on any weapon, so no weapon record is patched and mod-added guns
  work too. Technique credit: IDEK / spacefiddle (Perforation). No F4SE.

  Console:  cqf ANYA_Main Menu | Apply <type 0-23> | Clear | LoadLast | GiveItems | Status }

Actor PlayerRef
AnyAmmo:Forms Cat
ObjectReference Holding      ; hidden, disabled container: spare copies wait here during a swap
int lastPick = -1
bool busy = false
bool logOpen = false

; =====================================================================================
; Lifecycle
; =====================================================================================
Event OnQuestInit()
  Init()
EndEvent

Function Init()
  PlayerRef = Game.GetPlayer()
  Cat = (Self as Quest) as AnyAmmo:Forms
  RegisterForRemoteEvent(PlayerRef, "OnPlayerLoadGame")
  RegisterForRemoteEvent(PlayerRef, "OnItemEquipped")
  GiveItems()
  Log("Init. types=" + Cat.TypeCount())
EndFunction

Event Actor.OnPlayerLoadGame(Actor akSender)
  logOpen = false
  busy = false
  EmptyHolding()   ; never leave the player's guns parked after an interrupted swap
  GiveItems()
EndEvent

; Two of each, so using one never drops the stack to zero and loses its favorites slot.
Function GiveItems()
  TopUp(Cat.Selector)
  TopUp(Cat.Quick)
EndFunction

Function TopUp(Form item)
  int have = PlayerRef.GetItemCount(item)
  If have < 2
    PlayerRef.AddItem(item, 2 - have, True)
  EndIf
EndFunction

Event Actor.OnItemEquipped(Actor akSender, Form akBaseObject, ObjectReference akReference)
  If akBaseObject == Cat.Selector
    TopUp(Cat.Selector)
    Utility.Wait(0.3)     ; does not tick while the Pip-Boy is open, so the menu appears after it closes
    Menu()
  ElseIf akBaseObject == Cat.Quick
    TopUp(Cat.Quick)
    Utility.Wait(0.3)
    LoadLast()
  EndIf
EndEvent

; =====================================================================================
; Menus
; =====================================================================================
Function Menu()
  bool open = True
  While open
    int c = Cat.MenuMain.Show(0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0)
    If c == 0
      open = !PickFrom(Cat.MenuEnergy, 0)
    ElseIf c == 1
      open = !PickFrom(Cat.MenuExplosives, 8)
    ElseIf c == 2
      open = !PickFrom(Cat.MenuOddities, 16)
    ElseIf c == 3
      Clear()
      open = False
    ElseIf c == 4
      LoadLast()
      open = False
    ElseIf c == 5
      Options()
    Else
      open = False
    EndIf
  EndWhile
EndFunction

; Each page lists exactly 8 types and then "Back" (enforced by the plugin builder).
bool Function PickFrom(Message page, int first)
  int c = page.Show(0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0)
  If c >= 0 && c < 8
    Apply(first + c)
    Return True
  EndIf
  Return False
EndFunction

Function Options()
  int c = Cat.MenuOptions.Show(0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0)
  If c == 0
    Cat.ConvertAmmo.SetValue(0.0)
    Debug.Notification("Any Ammo: guns keep using their own ammo.")
  ElseIf c == 1
    Cat.ConvertAmmo.SetValue(1.0)
    Debug.Notification("Any Ammo: guns will consume the new ammo type.")
  ElseIf c == 2
    Cat.LegendarySlot.SetValue(0.0)
    Debug.Notification("Any Ammo: using the free slot.")
  ElseIf c == 3
    Cat.LegendarySlot.SetValue(1.0)
    Debug.Notification("Any Ammo: using the legendary slot. This replaces legendary effects.")
  EndIf
EndFunction

; =====================================================================================
; The switch
; =====================================================================================
Function Apply(int type)
  If type < 0 || type >= Cat.TypeCount()
    Debug.Notification("Any Ammo: unknown type " + type)
    Return
  EndIf
  lastPick = type
  Weapon gun = HeldGun()
  If gun == None
    Return
  EndIf
  ObjectMod m = ActiveList().GetAt(type) as ObjectMod
  If m == None
    Log("ERROR: no object mod for type " + type)
    Debug.Notification("Any Ammo: internal error, see log.")
    Return
  EndIf
  If Swap(gun, m, None, None, None)
    Debug.Notification("Now firing: " + Cat.TypeName(type))
  ElseIf Cat.LegendarySlot.GetValue() < 1.0
    Debug.Notification("Any Ammo: this weapon refused the change. Try Options > Slot: legendary.")
  Else
    Debug.Notification("Any Ammo: this weapon refused the change.")
  EndIf
EndFunction

Function LoadLast()
  If lastPick < 0
    Debug.Notification("Any Ammo: pick something with the Selector first.")
  Else
    Apply(lastPick)
  EndIf
EndFunction

; Back to normal: push a blank mod into our slot (which evicts whatever of ours is there), then
; take the blank off again. The last pick's mods are also removed by name as a second line.
Function Clear()
  Weapon gun = HeldGun()
  If gun == None
    Return
  EndIf
  ObjectMod blank = Cat.BlankFree
  ObjectMod a = None
  ObjectMod b = None
  If Cat.LegendarySlot.GetValue() >= 1.0
    blank = Cat.BlankLeg
    If lastPick >= 0
      a = Cat.ModsLeg.GetAt(lastPick) as ObjectMod
      b = Cat.ModsLegAmmo.GetAt(lastPick) as ObjectMod
    EndIf
  ElseIf lastPick >= 0
    a = Cat.ModsFree.GetAt(lastPick) as ObjectMod
    b = Cat.ModsFreeAmmo.GetAt(lastPick) as ObjectMod
  EndIf
  Swap(gun, blank, blank, a, b)
  Debug.Notification("Any Ammo: back to normal.")
EndFunction

Weapon Function HeldGun()
  Weapon gun = PlayerRef.GetEquippedWeapon(0)
  If gun == None
    Debug.Notification("Any Ammo: equip a gun first.")
    Return None
  EndIf
  If gun.GetAmmo() == None
    Debug.Notification("Any Ammo: that weapon doesn't use ammo.")
    Return None
  EndIf
  Return gun
EndFunction

FormList Function ActiveList()
  bool ammo = Cat.ConvertAmmo.GetValue() >= 1.0
  If Cat.LegendarySlot.GetValue() >= 1.0
    If ammo
      Return Cat.ModsLegAmmo
    EndIf
    Return Cat.ModsLeg
  EndIf
  If ammo
    Return Cat.ModsFreeAmmo
  EndIf
  Return Cat.ModsFree
EndFunction

; Attach `add` to the held gun, then detach up to three mods.
; The inventory functions act on "an" item of that base type, not specifically the one in hand, so
; spare copies of the same gun are parked in a hidden container for the duration. That leaves one
; candidate, which ends up converted and equipped.
bool Function Swap(Weapon gun, ObjectMod add, ObjectMod drop1, ObjectMod drop2, ObjectMod drop3)
  If busy
    Return False
  EndIf
  busy = True

  int before = PlayerRef.GetItemCount(gun)
  int parked = 0
  If before > 1 && Cat.Isolate.GetValue() >= 1.0
    ObjectReference box = GetHolding()
    If box != None        ; never RemoveItem toward None: that would destroy the spares
      PlayerRef.RemoveItem(gun, before - 1, True, box)
      parked = box.GetItemCount(gun)
    EndIf
  EndIf

  bool ok = PlayerRef.AttachModToInventoryItem(gun, add)
  If drop1 != None
    PlayerRef.RemoveModFromInventoryItem(gun, drop1)
  EndIf
  If drop2 != None
    PlayerRef.RemoveModFromInventoryItem(gun, drop2)
  EndIf
  If drop3 != None
    PlayerRef.RemoveModFromInventoryItem(gun, drop3)
  EndIf

  Utility.Wait(0.1)
  If PlayerRef.GetEquippedWeapon(0) != gun && PlayerRef.GetItemCount(gun) > 0
    PlayerRef.EquipItem(gun, False, True)
  EndIf

  If parked > 0
    Holding.RemoveItem(gun, parked, True, PlayerRef)
  EndIf
  EmptyHolding()
  int after = PlayerRef.GetItemCount(gun)
  Log("Swap gun=" + gun + " mod=" + add + " ok=" + ok + " copies " + before + "->" + after + " parked=" + parked)
  If after != before
    Log("WARNING: copy count changed during swap")
  EndIf
  busy = False
  Return ok
EndFunction

ObjectReference Function GetHolding()
  If Holding == None
    Holding = PlayerRef.PlaceAtMe(Cat.HoldingBase, 1, True, True, False)
    Log("Holding container created: " + Holding)
  EndIf
  Return Holding
EndFunction

Function EmptyHolding()
  If Holding != None
    Holding.RemoveAllItems(PlayerRef, False)
  EndIf
EndFunction

; =====================================================================================
; Diagnostics
; =====================================================================================
Function Status()
  Weapon gun = PlayerRef.GetEquippedWeapon(0)
  string line = "gun=" + gun + " lastPick=" + lastPick + " convertAmmo=" + Cat.ConvertAmmo.GetValue() + " legendarySlot=" + Cat.LegendarySlot.GetValue() + " isolate=" + Cat.Isolate.GetValue() + " holding=" + Holding
  Log(line)
  Debug.Notification("Any Ammo: " + line)
EndFunction

Function Log(string msg)
  If Cat.DebugLog.GetValue() < 1.0
    Return
  EndIf
  If !logOpen
    Debug.OpenUserLog("AnyAmmo")
    logOpen = true
  EndIf
  Debug.TraceUser("AnyAmmo", msg, 0)
EndFunction
