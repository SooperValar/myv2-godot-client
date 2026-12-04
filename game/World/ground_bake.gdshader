shader_type canvas_item;
render_mode unshaded, blend_disabled;

// Draws the natural ground of the whole view into the ground picture, one game pixel per texel, only when the ground
// in view changes (GroundPicture). Each ground is one 4 x 4-tile pattern in map space, stacked in the atlas. Where
// grounds meet, each pixel takes the ground whose nearby tiles pull hardest at a slightly wavy point; the lower ground
// gets a dark lip along the edge, and anything standing above a pixel just up the screen shows its face there: the
// earth bank above water, the curb of paving, the boards of a walkway over water. Pixels of tiles that are not natural
// ground stay clear, so their own floor sprites show.

uniform sampler2D tiles : filter_nearest;        // per view tile: b = ground id (0 none, 1 to ground_count natural, 30 other floor, 31 paving), a = wall standing on it
uniform sampler2D atlas : filter_nearest;
uniform sampler2D warp : filter_nearest;         // map-space shift of the edge, rg, repeating every WARP_PERIOD tiles
uniform vec2 picture_origin;                     // the picture's top-left in floor-layer pixels
uniform vec2 picture_size;
uniform vec2 tile_origin;                        // floor-layer position of view tile (0, 0)
uniform vec2 map_origin;                         // map position of view tile (0, 0)
uniform int view_size = 54;
uniform int ground_count;                        // natural grounds are ids 1 to ground_count, in the atlas in that order
uniform int ground_priority[32];                 // by id: the higher grows over the lower where they meet
uniform int ground_traits[32];                   // by id: LIFTS, SUNKEN

const int NONE = 0;
const int DECK = 30;
const int PAVED = 31;
const int LIFTS = 1;
const int SUNKEN = 2;
const float TEXELS_PER_TILE = 32.0;
const float PATTERN_TILES = 4.0;
const float WARP_PERIOD = 16.0;
const float PULL_RADIUS = 1.0;
const float OWN_GROUND_REACH = 0.3;
const int BANK_HEIGHT = 4;
const int BANK_SHADOW = 3;
const int RAISED_FACE = 3;
const int RAISED_SHADOW = 2;
const float LIP_DARKENING = 0.7;
const float SHADOW_DARKENING = 0.72;
const float WALL_SHADE_REACH = 1.25;
const float WALL_SHADE_DEPTH = 0.45;
const vec3 LIFTED_TINT = vec3(1.12, 1.15, 1.05);
const vec3 BANK[4] = vec3[](vec3(124.0, 100.0, 68.0), vec3(98.0, 78.0, 54.0), vec3(80.0, 63.0, 44.0), vec3(64.0, 50.0, 36.0));
const vec3 CURB[3] = vec3[](vec3(176.0, 172.0, 164.0), vec3(104.0, 100.0, 94.0), vec3(78.0, 74.0, 70.0));
const vec3 DECK_EDGE[3] = vec3[](vec3(92.0, 60.0, 34.0), vec3(68.0, 44.0, 26.0), vec3(50.0, 32.0, 18.0));

int ground_at_tile(ivec2 tile) {
	if (tile.x < 0 || tile.y < 0 || tile.x >= view_size || tile.y >= view_size) {
		return NONE;
	}
	return int(texelFetch(tiles, tile, 0).b * 255.0 + 0.5);
}

bool is_ground(int id) { return id >= 1 && id <= ground_count; }
int priority(int id) { return ground_priority[id]; }
bool lifts(int id) { return (ground_traits[id] & LIFTS) != 0; }
bool sunken(int id) { return (ground_traits[id] & SUNKEN) != 0; }

// The view tile a game pixel belongs to and its continuous position in view tiles (u along columns, v along rows).
// A pixel on a row where two diamonds meet belongs to the tile whose full-width middle row it is, like the sprites.
void locate(ivec2 pixel, out ivec2 tile, out vec2 position) {
	float across = (picture_origin.x + float(pixel.x) + 0.5 - tile_origin.x) / 16.0;
	float down = (picture_origin.y + float(pixel.y) - tile_origin.y + 8.0) / 8.0;
	position = vec2((across + down) / 2.0 + 0.5, (across - down) / 2.0 + 0.5);
	if (fract(down) == 0.0) {
		float sum = 2.0 * round((across - down) / 2.0) + down;
		tile = ivec2(int((sum + down) / 2.0), int((sum - down) / 2.0));
	} else {
		tile = ivec2(int(floor(position.x)), int(floor(position.y)));
	}
}

vec2 warped(vec2 position) {
	vec2 map_position = position + map_origin;
	ivec2 cell = ivec2(mod(floor(map_position * TEXELS_PER_TILE), WARP_PERIOD * TEXELS_PER_TILE));
	return position + texelFetch(warp, cell, 0).rg;
}

int pulled(int id, int centre) { return is_ground(id) ? id : centre; }

int ground_at(ivec2 pixel) {
	ivec2 tile; vec2 position;
	locate(pixel, tile, position);
	int centre = ground_at_tile(tile);
	if (!is_ground(centre)) {
		return centre;
	}
	vec2 point = warped(position);
	vec2 own = vec2(tile) + 0.5;
	if (abs(point.x - own.x) <= OWN_GROUND_REACH && abs(point.y - own.y) <= OWN_GROUND_REACH) {
		return centre;
	}
	int ids[9];
	float pulls[9];
	int count = 0;
	for (int step_y = -1; step_y <= 1; step_y++) {
		for (int step_x = -1; step_x <= 1; step_x++) {
			ivec2 near = tile + ivec2(step_x, step_y);
			vec2 offset = point - (vec2(near) + 0.5);
			vec2 square = offset * offset;
			float reach = max(0.0, 1.0 - sqrt(dot(square, square)) / (PULL_RADIUS * PULL_RADIUS));
			int id = pulled(ground_at_tile(near), centre);
			int slot = count;
			for (int known = 0; known < count; known++) {
				if (ids[known] == id) { slot = known; }
			}
			if (slot == count) {
				ids[count] = id;
				pulls[count] = 0.0;
				count++;
			}
			pulls[slot] += reach * reach;
		}
	}
	int strongest = centre;
	float strongest_pull = 0.0;
	for (int known = 0; known < count; known++) {
		if (ids[known] == centre) { strongest_pull = pulls[known]; }
	}
	for (int known = 0; known < count; known++) {
		bool stronger = pulls[known] > strongest_pull;
		bool tie_to_lower = pulls[known] == strongest_pull && strongest != centre && ids[known] < strongest;
		if (stronger || tie_to_lower) {
			strongest = ids[known];
			strongest_pull = pulls[known];
		}
	}
	return strongest;
}

// Ground at the foot of a wall is darker, more so the closer it is. Each wall tile adds a soft round blob, so a wall
// running across the screen (a staircase of tiles in map space) still casts an even band.
float wall_shade(ivec2 tile, vec2 position) {
	float covered = 0.0;
	for (int step_y = -1; step_y <= 1; step_y++) {
		for (int step_x = -1; step_x <= 1; step_x++) {
			ivec2 near = tile + ivec2(step_x, step_y);
			if (near.x < 0 || near.y < 0 || near.x >= view_size || near.y >= view_size) {
				continue;
			}
			if (texelFetch(tiles, near, 0).a > 0.5) {
				vec2 offset = position - (vec2(near) + 0.5);
				float closeness = max(0.0, 1.0 - dot(offset, offset) / (WALL_SHADE_REACH * WALL_SHADE_REACH));
				covered += closeness * closeness;
			}
		}
	}
	return 1.0 - WALL_SHADE_DEPTH * smoothstep(0.0, 1.0, min(covered, 1.0));
}

int raised_at(ivec2 pixel) {
	ivec2 tile; vec2 position;
	locate(pixel, tile, position);
	return ground_at_tile(tile);
}

vec3 pattern(int id, vec2 position) {
	vec2 map_position = mod(position + map_origin, PATTERN_TILES) * TEXELS_PER_TILE;
	ivec2 texel = ivec2(floor(map_position)) + ivec2(0, (id - 1) * int(PATTERN_TILES * TEXELS_PER_TILE));
	return texelFetch(atlas, texel, 0).rgb;
}

bool plain_tile(ivec2 tile, int centre) {
	for (int step_y = -1; step_y <= 1; step_y++) {
		for (int step_x = -1; step_x <= 1; step_x++) {
			int near = ground_at_tile(tile + ivec2(step_x, step_y));
			if (near != centre && near != NONE) { return false; }
		}
	}
	return true;
}

void fragment() {
	ivec2 pixel = ivec2(floor(UV * picture_size));
	ivec2 tile; vec2 position;
	locate(pixel, tile, position);
	int centre = ground_at_tile(tile);
	if (!is_ground(centre)) {
		COLOR = vec4(0.0);
	} else if (plain_tile(tile, centre)) {
		COLOR = vec4(pattern(centre, position) * wall_shade(tile, position), 1.0);
	} else {
		int id = ground_at(pixel);
		vec3 colour = pattern(id, position);
		bool edged = false;
		int reach = sunken(id) ? BANK_HEIGHT + BANK_SHADOW : RAISED_FACE + RAISED_SHADOW;
		for (int up = 1; up <= reach && !edged; up++) {
			int above_tile = raised_at(pixel - ivec2(0, up));
			if (above_tile == PAVED || (above_tile == DECK && sunken(id))) {
				edged = true;
				if (up <= RAISED_FACE) {
					colour = (above_tile == PAVED ? CURB[up - 1] : DECK_EDGE[up - 1]) / 255.0;
				} else if (up <= RAISED_FACE + RAISED_SHADOW) {
					colour *= SHADOW_DARKENING;
				}
			} else if (sunken(id) && is_ground(ground_at(pixel - ivec2(0, up))) && !sunken(ground_at(pixel - ivec2(0, up)))) {
				edged = true;
				colour = up <= BANK_HEIGHT ? BANK[up - 1] / 255.0 : colour * SHADOW_DARKENING;
			}
		}
		if (!edged) {
			bool lower_nearby = false;
			ivec2 steps[4] = ivec2[](ivec2(1, 0), ivec2(-1, 0), ivec2(0, 1), ivec2(0, -1));
			for (int index = 0; index < 4 && !edged; index++) {
				int near = ground_at(pixel + steps[index]);
				if (is_ground(near) && priority(near) > priority(id)) {
					edged = true;
					colour *= LIP_DARKENING;
				}
				lower_nearby = lower_nearby || (is_ground(near) && priority(near) < priority(id));
			}
			if (!edged && lower_nearby && lifts(id)) {
				colour = min(colour * LIFTED_TINT, vec3(1.0));
			}
		}
		COLOR = vec4(colour * wall_shade(tile, position), 1.0);
	}
}
