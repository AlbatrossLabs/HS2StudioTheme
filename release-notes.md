<!--
Release notes for the next version of Studio Theme, filled in as the code changes.
Optional: a sentence or two up here. Then one line per change under its heading ("- ..."); empty headings are left out.
release.bat opens this in Notepad before publishing, uploads it as a draft GitHub release, saves a copy to
docs\releases\<version>.md, adds it to CHANGELOG.md and empties this file for the next version.
-->

Studio Theme 1.0. Since 0.15.5: a Graphics preset for every camera, culling distance per saved view, an eye for lights, a choice of which FK / IK orbs and map handles show, a toolbar that keeps your layout, and a long round of fixes and speed-ups. About 0.1 ms per frame in an empty scene.

### ADD
- A Graphics preset per camera. Pick one at the bottom right of the camera settings card (*Set camera graphics preset*), in the camera menu, or from a view number's right-click menu. Switching to that camera or view loads it, so one scene can have a day camera and a night camera. *Default* is Graphics' own startup look, used only once some camera in the scene has a preset, so scenes without presets keep their settings. Saved with the scene. Works with Graphics 3.x and 0.5; Camera Sweep 0.9.7 shoots each camera with its look.
- Each saved camera view keeps its own culling distance (Clip) and Graphics preset, with Studio's slots and with MoarCamz's numbered buttons and next / previous keys.
- Lights get an eye in the workspace. Hiding a light, or the folder it's in, turns it off; the eye is saved with the scene. F1 › Studio › *Hidden lights are off* (on by default).
- F1 › Studio › *FK and IK orbs*: show the orbs on every object (Studio's way), only on what's selected in the workspace, or no item orbs. Items' white centre spheres follow the setting.
- F1 › Studio › *Map object handles*: the white dots ObjectMap puts on every piece of a map can be shown, shown only on the selected piece, or hidden.
- Rename from the right-click menu: Enter or a click elsewhere keeps the name, Esc cancels, and Studio's shortcuts stay quiet while you type.
- F1 › Debug › *Log performance* writes the theme's heaviest per-frame work to the log every 5 seconds, for bug reports.

### CHANGE
- Toolbar buttons keep the places they already had (KKAPI's, including ones you set) and can be dragged anywhere on screen. F1 › *Toolbar grid at the left* tidies them into a grid.
- Dropping a toolbar button on a taken spot swaps the two; dragging it back swaps them back.
- Tidier camera settings card: Dis, FOV and Clip boxes match the Pos boxes, the drag pads start level with the Pos row, and the XZ switch sits level with the Y and Dis labels.
- Past ten camera slots, the camera bar keeps its width and the numbers scroll inside it. The mouse wheel scrolls them only when there are more slots than fit.
- Long list names end in "…" and scroll on hover in every column, with the whole name in a tooltip beside the list. The breadcrumb under the Add lists shows names in full.
- Right-click a character › *Swap character…* opens Add › Girls / Boys, where *Change character* keeps the pose and position.
- The workspace's right-click menu includes KKAPI's items (Select children, and other plugins' entries).
- Much less work per frame: every themed control shares one update, and labels, rows, glass and the toolbar only redo work when something changed.

### FIX
- The scene-camera menu switches cameras, scrolls with many cameras, and Studio's own camera dropdown no longer pops up underneath.
- Culling distance works with Graphics' Near Clip turned on.
- The glass no longer turns flat white on some setups at startup.
- Exit, Reset and Delete confirmations get a glass card that says what they do, with a red Reset / Delete button.
- Right-clicking between two characters picks the one under the pointer; right-clicking the other while the menu is open switches to them.
- Switching F1 › *Toolbar grid* no longer leaves most of Studio unthemed.
- The theme no longer resets toolbar buttons you placed with KKAPI, and a button that shares its name with another plugin's no longer ends up under another button.
- Accessory On / Off toggles work with long accessory names.
- Layout: field numbers centred at the normal size; labels at a panel's left edge all start the same distance in (FK matches IK); section headers centred with room below; Screen Effect's chevrons at the right end; Anim's list and its Kinematics menus line up; Joint Adjustment and Character Light labels show whole; Kinematics bars and plugin sliders stay inside the panel; On / Half / Off sliders sit at the right end of their rows; check-box labels match the rest in size.
- HS2_EyeLookAdjuster's Gaze Control box gets the glass look and a title.
- Quitting Studio no longer fills the log with "Restore step failed" lines.
