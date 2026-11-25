extends "res://tests/godot/checks.gd"
## Spec 003 - checks added in the verify pass, for what the red-pass checks of AC-11 left open.
##
## spec003_macos_look_and_caret.gd reads the shadow of every editor panel that draws one, so a card with no
## shadow at all, or with square corners, would pass there. These checks read the four cards themselves.
##
## The contract names two of the cards (%FilesPanel, and %ModulesPanel, which spec 007 renamed from
## %FunctionsPanel). The code card and the Console card
## have no name: they are the panels that hold %CodeInput and %Console (AC-10: "the code area" card and
## "the Console" card), found as the nearest panel above each.
##
##   ./game/tools/godot.ps1 --headless --path game --script res://tests/godot/spec003_verify_cards.gd

const EDITOR_SCENE := "res://UI/CodeEditor/CodeEditor.tscn"

const CARD_RADIUS := 10
const CARD_SHADOW := "#000000"
const CARD_SHADOW_OPACITY := 0.12
const CARD_SHADOW_WIDTH := 3
const CARD_SHADOW_SHIFT := Vector2(0, 1)
const CARD_CONTENT_INSET := 8


## AC-11: "Each card has all four corners rounded with a 10 px radius and a soft shadow ... black at 12 %
## opacity, 3 px wide, shifted 1 px down."
func AC11_each_of_the_four_cards_has_10px_corners_and_the_card_shadow() -> void:
	for card: Array in _cards():
		var panel: Control = card[0]
		var what: String = card[1]
		var box := flat_box(panel, "panel", what)
		if box == null:
			continue
		expect_corner_radius(box, CARD_RADIUS, what)
		expect_colour(box.shadow_color, CARD_SHADOW, "%s, shadow colour" % what, CARD_SHADOW_OPACITY)
		expect_eq(box.shadow_size, CARD_SHADOW_WIDTH, "%s, shadow width" % what)
		expect_eq(box.shadow_offset, CARD_SHADOW_SHIFT, "%s, shadow shift (right, down)" % what)


## AC-11: "No text, line number, scrollbar or button touches or crosses a card's edge or its rounded
## corners: content stays at least 8 px inside." A panel places what it holds inside the content margins
## of its box, so each of the four margins must be at least 8 px.
func AC11_each_card_keeps_its_content_at_least_8px_inside() -> void:
	for card: Array in _cards():
		var panel: Control = card[0]
		var what: String = card[1]
		var box: StyleBox = panel.get_theme_stylebox("panel")
		if box == null:
			problem("%s: there is no panel box." % what)
			continue
		var margins := [box.get_margin(SIDE_LEFT), box.get_margin(SIDE_TOP), box.get_margin(SIDE_RIGHT), box.get_margin(SIDE_BOTTOM)]
		for margin: float in margins:
			if margin < CARD_CONTENT_INSET:
				problem("%s: content is placed %s px from the card's edges (left, top, right, bottom); expected at least %d px on every side."
						% [what, margins, CARD_CONTENT_INSET])
				break


# --- Helpers ---------------------------------------------------------------------------------------

## The four cards, each with a name for the messages. Missing ones are reported and left out.
func _cards() -> Array:
	var cards := []
	if not ResourceLoader.exists(EDITOR_SCENE):
		problem("%s does not exist." % EDITOR_SCENE)
		return cards
	var editor := (load(EDITOR_SCENE) as PackedScene).instantiate() as Control
	if editor == null:
		problem("The root of %s is not a Control." % EDITOR_SCENE)
		return cards
	# Spec 010 AC-30: a fresh empty save folder of the check's own, never the player's save.
	use_own_save_folder(editor)
	root.add_child(editor)

	var files := _panel(editor.get_node_or_null("%FilesPanel"), "%FilesPanel", false)
	var code := _panel(editor.get_node_or_null("%CodeInput"), "%CodeInput", true)
	var console := _panel(editor.get_node_or_null("%Console"), "%Console", true)
	var modules := _panel(editor.get_node_or_null("%ModulesPanel"), "%ModulesPanel", false)
	if files != null:
		cards.append([files, "The Files card"])
	if code != null:
		cards.append([code, "The code card"])
	if console != null:
		cards.append([console, "The Console card"])
	if modules != null:
		cards.append([modules, "The Modules card"])
	return cards


## `node` itself when `above` is false, else the nearest panel above it. Null, with the problem reported,
## when there is none.
func _panel(node: Node, name: String, above: bool) -> Control:
	if node == null:
		problem("The code editor has no node with the scene-unique name %s." % name.substr(1))
		return null
	var at := node.get_parent() if above else node
	while at != null and not (at is PanelContainer or at is Panel):
		at = at.get_parent()
	if at == null:
		problem("There is no panel %s %s." % ["above" if above else "at", name])
		return null
	return at as Control
