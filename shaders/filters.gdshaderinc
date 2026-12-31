// For shaders that print a picture of the game in other colors. Players can turn that off for every kind of picture, and
// then it keeps its own. Matches Filters.
global uniform int csui_filters;
// Matches PictureKind. Pictures of the kind 0 are always printed.
uniform int picture_kind = 0;

bool is_filtered() {
	return ((csui_filters >> picture_kind) & 1) == 1;
}
