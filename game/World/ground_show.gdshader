shader_type canvas_item;

// Shows the baked ground picture with each tile's light, as the floor sprites get it: the brightness, then the same
// tints as sprite_tint.gdshader, then the highlight and the selected-area green. See-through pixels are the dark at the
// foot of walls over built floors, shown as they are.

uniform sampler2D tiles : filter_nearest;        // per view tile: r = brightness, g = look bits
uniform vec2 picture_origin;
uniform vec2 tile_origin;
uniform float highlight_brightness = 2.0;

const int GREY = 1;
const int INFRARED = 2;
const int UNDERWATER = 4;
const int HIGHLIGHT = 8;
const int SELECTED = 16;

ivec2 tile_of(vec2 pixel) {
	float across = (picture_origin.x + pixel.x + 0.5 - tile_origin.x) / 16.0;
	float down = (picture_origin.y + pixel.y - tile_origin.y + 8.0) / 8.0;
	if (fract(down) == 0.0) {
		float sum = 2.0 * round((across - down) / 2.0) + down;
		return ivec2(int((sum + down) / 2.0), int((sum - down) / 2.0));
	}
	return ivec2(int(floor((across + down) / 2.0 + 0.5)), int(floor((across - down) / 2.0 + 0.5)));
}

void fragment() {
	vec4 color = texture(TEXTURE, UV);
	if (color.a == 0.0) {
		discard;
	}
	if (color.a == 1.0) {
		vec2 pixel = floor(UV / TEXTURE_PIXEL_SIZE);
		vec4 tile = texelFetch(tiles, tile_of(pixel), 0);
		int look = int(tile.g * 255.0 + 0.5);
		color.rgb *= tile.r;
		if ((look & GREY) != 0) {
			color.rgb = vec3((color.r + color.g + color.b) / 3.0 * 0.5);
		}
		if ((look & INFRARED) != 0) {
			color.rgb = vec3((color.r + color.g + color.b) / 3.0, 0.0, 0.0);
		}
		if ((look & UNDERWATER) != 0) {
			float average = (color.r + color.g + color.b) / 3.0;
			color.rgb = clamp(vec3((color.r + average) / 3.0, (color.g + average) / 2.0, color.b + average * 1.2), 0.0, 1.0);
		}
		if ((look & HIGHLIGHT) != 0) {
			color.rgb *= highlight_brightness;
		}
		if ((look & SELECTED) != 0) {
			color.g += 0.5;
		}
	}
	COLOR = color;
}
