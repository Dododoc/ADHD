# Style test prompts used

## Generation and inspection results

- Completed exactly 10 built-in image generation calls in the requested order. All succeeded on the first call; no retries or additional generations.
- Each response was 1672 × 941, approximately 16:9. FFmpeg center-cropped each to exactly 1664 × 936 (16:9), without scaling or upscaling. The documented 1536 × 1024 fallback was not needed because the tool returned a wider frame. Only cropped deliverables are stored in this project.
- Final comparison sheets: `mart_compare_v01.png`, `camp_compare_v01.png`. FFmpeg placed five labeled 640 × 360 previews in three columns and two rows; the sixth cell is blank. The comparison labels are added outside the generated scenes.
- Inspection: viewed every generated image at full resolution, then compared all five outputs for each place side by side with its original blockout in a temporary six-cell sheet. Temporary inspection sheets were removed afterward.
- Major semantic object groups are present in every output, but exact blockout geometry is not preserved. These are style studies, and should not be treated as exact camera/layout matches.
- No input images, existing Docs, Blender files, or Assets were edited. No commit or push was performed.

| File | Inspection flags | Observations |
| --- | --- | --- |
| mart_real_v01.png | 구도 어긋남 / 글자 있음 | Center butcher showcase, left sampling booth, right-front pallet, right-back toy island, cart and hanging signs present. Showcase and signs are lower than the blockout; cart is larger/higher, aisle and background proportions changed. Packaging has text-like markings and the promotion sign has a legible numeral-like “1” mark. A sampling worker's face is partly visible despite the no-faces constraint. |
| mart_flat_s1_v01.png | 구도 어긋남 | Required object groups present, but showcase and hanging signs are lower; cart is taller/larger, sampling booth gained a canopy. No clearly readable scene text found. Violet is used broadly, with additional pink meat and red cart accents outside the limited palette. |
| mart_flat_s2_v01.png | 구도 어긋남 | Required object groups present; showcase/sign height and cart/aisle proportions differ, sampling canopy added. No clearly readable scene text found. Orange extends to packaging and display graphics, beyond real light sources. |
| mart_dot_s1_v01.png | 구도 어긋남 | Required object groups and halftone shading present; center showcase is lower, cart larger, booth canopy absent but a worker added. No clearly readable scene text found. Cart caps are violet instead of red; dots are irregular in some areas and pink meat adds palette colors. |
| mart_dot_s2_v01.png | 구도 어긋남 | Required object groups and halftone shading present; showcase/sign/cart proportions differ and booth canopy added. No clearly readable scene text found. Orange extends to products and display graphics; shadow dots vary in size and spacing. |
| camp_real_v01.png | 구도 어긋남 | Grill/tongs/right hand, middle table, right fire pit and wood, left tent/tarp and top-center sky present. Table is wider and farther from the foreground, chairs and rear objects move, tree silhouettes occupy more sky. No clearly readable scene text found. Phone appears screen-up rather than face-down. |
| camp_flat_s1_v01.png | 구도 어긋남 | Required object groups present; tent/table/chairs/grill positions and proportions change, right-back block interpreted as a vehicle, canopy edge shifts. No clearly readable scene text found. Purple flame and food accents extend beyond subtle palette accents; smoke is thick rather than thin. |
| camp_flat_s2_v01.png | 구도 어긋남 | Required object groups present; table widens and moves backward, chairs rearranged, grill and hand moved toward lower center/right, canopy shape changes. No clearly readable scene text found. Food retains some green and orange; smoke is thick. |
| camp_dot_s1_v01.png | 구도 어긋남 | Required object groups and halftone shading present; table and chairs rearranged, grill moves lower/right, canopy edge shifts, right-back block becomes a fabric screen. No clearly readable scene text found. Dots also cover illuminated tarp, chairs and smoke, rather than shadows only; extra beige and purple food accents present. |
| camp_dot_s2_v01.png | 구도 어긋남 | Required object groups and halftone shading present; wider table moved backward, grill/chairs/fire pit move and canopy shape changes, right-back block becomes a fabric screen. No clearly readable scene text found. Halftone also covers lit surfaces and smoke; food retains green/orange. |

Flagged outputs were kept as requested, without regenerating them.


- Tool: built-in image_gen.imagegen
- Date: 2026-11-23 (Asia/Seoul)
- Prompts below are passed verbatim, with input images in listed order.
- No additional generation or quality retries. Inspection notes will be recorded after generation.

## mart_real_v01.png

Inputs (ordered):
1. `Art/Renders/mart/mart_P1_hub_blockout_v01_0001.png`
2. `Art/Reference/mart/mart_ref_01.png`
3. `Art/Reference/mart/mart_ref_02.png`
4. `Art/Reference/mart/mart_ref_04.png`
5. `Art/Reference/mart/mart_ref_cart.png`

Prompt:

```text
Image 1 is a grey 3D blockout of my scene, seen from a first-person camera. Keep its exact camera angle, lens, horizon height, and the position, size and silhouette of every object. Replace the grey boxes with real objects as described below. Use the other attached photos only as reference for the look of the place and objects (and, if a poster-like graphic is attached, only for its color palette and texture, not its content). No readable text or letters anywhere, no logos, no people's faces. Wide 16:9 frame. Keep the top quarter of the frame relatively dark and simple.

Scene: inside a busy Korean hypermarket, first-person view while pushing a shopping cart. Center: a butcher counter with a refrigerated glass showcase full of packed pork belly, with a lit back wall. Left: a food sampling booth with a little steam. Right front: a promotion pallet stacked with bundled snack packs and a blank 1+1 style sign. Right back: a toy island with colorful brick-toy boxes, an escalator partly visible at the far right edge. Left and right edges: tall shelves densely packed with colorful products. Top: two blank hanging aisle category signs, exposed dark ceiling with rows of bright linear lights. Bottom center: the front of my chrome wire shopping cart with red plastic corner caps. A few shoppers, blurred and seen from the back.

Style: cinematic photograph, 24mm lens, natural low-key lighting with warm practical lights, realistic materials, subtle film grain, muted colors.
```

## mart_flat_s1_v01.png

Inputs (ordered):
1. `Art/Renders/mart/mart_P1_hub_blockout_v01_0001.png`
2. `Art/Reference/mart/mart_ref_02.png`
3. `Art/Reference/mart/mart_ref_cart.png`
4. `Art/Reference/keyvisual/sian1_keyvisual.png`

Prompt:

```text
Image 1 is a grey 3D blockout of my scene, seen from a first-person camera. Keep its exact camera angle, lens, horizon height, and the position, size and silhouette of every object. Replace the grey boxes with real objects as described below. Use the other attached photos only as reference for the look of the place and objects (and, if a poster-like graphic is attached, only for its color palette and texture, not its content). No readable text or letters anywhere, no logos, no people's faces. Wide 16:9 frame. Keep the top quarter of the frame relatively dark and simple.

Scene: inside a busy Korean hypermarket, first-person view while pushing a shopping cart. Center: a butcher counter with a refrigerated glass showcase full of packed pork belly, with a lit back wall. Left: a food sampling booth with a little steam. Right front: a promotion pallet stacked with bundled snack packs and a blank 1+1 style sign. Right back: a toy island with colorful brick-toy boxes, an escalator partly visible at the far right edge. Left and right edges: tall shelves densely packed with colorful products. Top: two blank hanging aisle category signs, exposed dark ceiling with rows of bright linear lights. Bottom center: the front of my chrome wire shopping cart with red plastic corner caps. A few shoppers, blurred and seen from the back.

Style: flat 2D motion-graphic illustration, cel shading with 2-3 tones, large graphic shadow shapes, clean simplified silhouettes, no texture noise. Limited palette only: near-black navy #0B0D14, mid grey #8C918C, off-white #EDEBE6 highlights, and one violet accent #8E6CFF used sparingly. Low saturation, moody.
```

## mart_flat_s2_v01.png

Inputs (ordered):
1. `Art/Renders/mart/mart_P1_hub_blockout_v01_0001.png`
2. `Art/Reference/mart/mart_ref_02.png`
3. `Art/Reference/mart/mart_ref_cart.png`
4. `Art/Reference/keyvisual/sian2_keyvisual.png`

Prompt:

```text
Image 1 is a grey 3D blockout of my scene, seen from a first-person camera. Keep its exact camera angle, lens, horizon height, and the position, size and silhouette of every object. Replace the grey boxes with real objects as described below. Use the other attached photos only as reference for the look of the place and objects (and, if a poster-like graphic is attached, only for its color palette and texture, not its content). No readable text or letters anywhere, no logos, no people's faces. Wide 16:9 frame. Keep the top quarter of the frame relatively dark and simple.

Scene: inside a busy Korean hypermarket, first-person view while pushing a shopping cart. Center: a butcher counter with a refrigerated glass showcase full of packed pork belly, with a lit back wall. Left: a food sampling booth with a little steam. Right front: a promotion pallet stacked with bundled snack packs and a blank 1+1 style sign. Right back: a toy island with colorful brick-toy boxes, an escalator partly visible at the far right edge. Left and right edges: tall shelves densely packed with colorful products. Top: two blank hanging aisle category signs, exposed dark ceiling with rows of bright linear lights. Bottom center: the front of my chrome wire shopping cart with red plastic corner caps. A few shoppers, blurred and seen from the back.

Style: flat 2D motion-graphic illustration, cel shading with 2-3 tones, large graphic shadow shapes, clean simplified silhouettes, no texture noise. Almost monochrome palette: near-black #0B0D14, greys, off-white #EDEBE6, plus only the warm orange of real light sources. Low saturation, moody, high contrast.
```

## mart_dot_s1_v01.png

Inputs (ordered):
1. `Art/Renders/mart/mart_P1_hub_blockout_v01_0001.png`
2. `Art/Reference/mart/mart_ref_02.png`
3. `Art/Reference/mart/mart_ref_cart.png`
4. `Art/Reference/keyvisual/sian1_keyvisual.png`

Prompt:

```text
Image 1 is a grey 3D blockout of my scene, seen from a first-person camera. Keep its exact camera angle, lens, horizon height, and the position, size and silhouette of every object. Replace the grey boxes with real objects as described below. Use the other attached photos only as reference for the look of the place and objects (and, if a poster-like graphic is attached, only for its color palette and texture, not its content). No readable text or letters anywhere, no logos, no people's faces. Wide 16:9 frame. Keep the top quarter of the frame relatively dark and simple.

Scene: inside a busy Korean hypermarket, first-person view while pushing a shopping cart. Center: a butcher counter with a refrigerated glass showcase full of packed pork belly, with a lit back wall. Left: a food sampling booth with a little steam. Right front: a promotion pallet stacked with bundled snack packs and a blank 1+1 style sign. Right back: a toy island with colorful brick-toy boxes, an escalator partly visible at the far right edge. Left and right edges: tall shelves densely packed with colorful products. Top: two blank hanging aisle category signs, exposed dark ceiling with rows of bright linear lights. Bottom center: the front of my chrome wire shopping cart with red plastic corner caps. A few shoppers, blurred and seen from the back.

Style: flat 2D motion-graphic illustration, cel shading with 2-3 tones, large graphic shadow shapes, clean simplified silhouettes, no texture noise. Limited palette only: near-black navy #0B0D14, mid grey #8C918C, off-white #EDEBE6 highlights, and one violet accent #8E6CFF used sparingly. Low saturation, moody.

Shadows and dark areas are rendered as a regular grid of round halftone dots, like dot-matrix typography; lit areas stay flat.
```

## mart_dot_s2_v01.png

Inputs (ordered):
1. `Art/Renders/mart/mart_P1_hub_blockout_v01_0001.png`
2. `Art/Reference/mart/mart_ref_02.png`
3. `Art/Reference/mart/mart_ref_cart.png`
4. `Art/Reference/keyvisual/sian2_keyvisual.png`

Prompt:

```text
Image 1 is a grey 3D blockout of my scene, seen from a first-person camera. Keep its exact camera angle, lens, horizon height, and the position, size and silhouette of every object. Replace the grey boxes with real objects as described below. Use the other attached photos only as reference for the look of the place and objects (and, if a poster-like graphic is attached, only for its color palette and texture, not its content). No readable text or letters anywhere, no logos, no people's faces. Wide 16:9 frame. Keep the top quarter of the frame relatively dark and simple.

Scene: inside a busy Korean hypermarket, first-person view while pushing a shopping cart. Center: a butcher counter with a refrigerated glass showcase full of packed pork belly, with a lit back wall. Left: a food sampling booth with a little steam. Right front: a promotion pallet stacked with bundled snack packs and a blank 1+1 style sign. Right back: a toy island with colorful brick-toy boxes, an escalator partly visible at the far right edge. Left and right edges: tall shelves densely packed with colorful products. Top: two blank hanging aisle category signs, exposed dark ceiling with rows of bright linear lights. Bottom center: the front of my chrome wire shopping cart with red plastic corner caps. A few shoppers, blurred and seen from the back.

Style: flat 2D motion-graphic illustration, cel shading with 2-3 tones, large graphic shadow shapes, clean simplified silhouettes, no texture noise. Almost monochrome palette: near-black #0B0D14, greys, off-white #EDEBE6, plus only the warm orange of real light sources. Low saturation, moody, high contrast.

Shadows and dark areas are rendered as a regular grid of round halftone dots, like dot-matrix typography; lit areas stay flat.
```

## camp_real_v01.png

Inputs (ordered):
1. `Art/Renders/camp/camp_C1_hub_blockout_v01_0001.png`
2. `Art/Reference/camp/camp_ref_02.png`
3. `Art/Reference/camp/camp_ref_03.png`
4. `Art/Reference/camp/camp_ref_05.png`

Prompt:

```text
Image 1 is a grey 3D blockout of my scene, seen from a first-person camera. Keep its exact camera angle, lens, horizon height, and the position, size and silhouette of every object. Replace the grey boxes with real objects as described below. Use the other attached photos only as reference for the look of the place and objects (and, if a poster-like graphic is attached, only for its color palette and texture, not its content). No readable text or letters anywhere, no logos, no people's faces. Wide 16:9 frame. Keep the top quarter of the frame relatively dark and simple.

Scene: a Korean auto-campsite at night, first-person view sitting low in a relax chair. Bottom center: a low charcoal brazier with a grill grate and pork belly slices, my right hand in a grey hoodie sleeve holding stainless tongs. Behind it: a low wooden roll table with stainless steel bowls, lettuce and perilla leaves, kimchi, paper cups, a supermarket plastic bag, a phone lying face down and a small bluetooth speaker. Right: a fire pit with flames and a stack of firewood. Left: a beige dome tent glowing softly from inside and a beige hexa tarp with warm string lights and one hanging lantern. Empty low relax chairs with wooden armrests around. Gravel ground. Dark navy night sky with distant pine silhouettes, thin grill smoke rising into the open sky at the top center.

Style: cinematic photograph, 24mm lens, natural low-key lighting with warm practical lights, realistic materials, subtle film grain, muted colors.
```

## camp_flat_s1_v01.png

Inputs (ordered):
1. `Art/Renders/camp/camp_C1_hub_blockout_v01_0001.png`
2. `Art/Reference/camp/camp_ref_02.png`
3. `Art/Reference/camp/camp_ref_05.png`
4. `Art/Reference/keyvisual/sian1_keyvisual.png`

Prompt:

```text
Image 1 is a grey 3D blockout of my scene, seen from a first-person camera. Keep its exact camera angle, lens, horizon height, and the position, size and silhouette of every object. Replace the grey boxes with real objects as described below. Use the other attached photos only as reference for the look of the place and objects (and, if a poster-like graphic is attached, only for its color palette and texture, not its content). No readable text or letters anywhere, no logos, no people's faces. Wide 16:9 frame. Keep the top quarter of the frame relatively dark and simple.

Scene: a Korean auto-campsite at night, first-person view sitting low in a relax chair. Bottom center: a low charcoal brazier with a grill grate and pork belly slices, my right hand in a grey hoodie sleeve holding stainless tongs. Behind it: a low wooden roll table with stainless steel bowls, lettuce and perilla leaves, kimchi, paper cups, a supermarket plastic bag, a phone lying face down and a small bluetooth speaker. Right: a fire pit with flames and a stack of firewood. Left: a beige dome tent glowing softly from inside and a beige hexa tarp with warm string lights and one hanging lantern. Empty low relax chairs with wooden armrests around. Gravel ground. Dark navy night sky with distant pine silhouettes, thin grill smoke rising into the open sky at the top center.

Style: flat 2D motion-graphic illustration, cel shading with 2-3 tones, large graphic shadow shapes, clean simplified silhouettes, no texture noise. Limited palette only: near-black navy #0B0D14, mid grey #8C918C, off-white #EDEBE6 highlights, and one violet accent #8E6CFF used sparingly. Low saturation, moody.
```

## camp_flat_s2_v01.png

Inputs (ordered):
1. `Art/Renders/camp/camp_C1_hub_blockout_v01_0001.png`
2. `Art/Reference/camp/camp_ref_02.png`
3. `Art/Reference/camp/camp_ref_05.png`
4. `Art/Reference/keyvisual/sian2_keyvisual.png`

Prompt:

```text
Image 1 is a grey 3D blockout of my scene, seen from a first-person camera. Keep its exact camera angle, lens, horizon height, and the position, size and silhouette of every object. Replace the grey boxes with real objects as described below. Use the other attached photos only as reference for the look of the place and objects (and, if a poster-like graphic is attached, only for its color palette and texture, not its content). No readable text or letters anywhere, no logos, no people's faces. Wide 16:9 frame. Keep the top quarter of the frame relatively dark and simple.

Scene: a Korean auto-campsite at night, first-person view sitting low in a relax chair. Bottom center: a low charcoal brazier with a grill grate and pork belly slices, my right hand in a grey hoodie sleeve holding stainless tongs. Behind it: a low wooden roll table with stainless steel bowls, lettuce and perilla leaves, kimchi, paper cups, a supermarket plastic bag, a phone lying face down and a small bluetooth speaker. Right: a fire pit with flames and a stack of firewood. Left: a beige dome tent glowing softly from inside and a beige hexa tarp with warm string lights and one hanging lantern. Empty low relax chairs with wooden armrests around. Gravel ground. Dark navy night sky with distant pine silhouettes, thin grill smoke rising into the open sky at the top center.

Style: flat 2D motion-graphic illustration, cel shading with 2-3 tones, large graphic shadow shapes, clean simplified silhouettes, no texture noise. Almost monochrome palette: near-black #0B0D14, greys, off-white #EDEBE6, plus only the warm orange of real light sources. Low saturation, moody, high contrast.
```

## camp_dot_s1_v01.png

Inputs (ordered):
1. `Art/Renders/camp/camp_C1_hub_blockout_v01_0001.png`
2. `Art/Reference/camp/camp_ref_02.png`
3. `Art/Reference/camp/camp_ref_05.png`
4. `Art/Reference/keyvisual/sian1_keyvisual.png`

Prompt:

```text
Image 1 is a grey 3D blockout of my scene, seen from a first-person camera. Keep its exact camera angle, lens, horizon height, and the position, size and silhouette of every object. Replace the grey boxes with real objects as described below. Use the other attached photos only as reference for the look of the place and objects (and, if a poster-like graphic is attached, only for its color palette and texture, not its content). No readable text or letters anywhere, no logos, no people's faces. Wide 16:9 frame. Keep the top quarter of the frame relatively dark and simple.

Scene: a Korean auto-campsite at night, first-person view sitting low in a relax chair. Bottom center: a low charcoal brazier with a grill grate and pork belly slices, my right hand in a grey hoodie sleeve holding stainless tongs. Behind it: a low wooden roll table with stainless steel bowls, lettuce and perilla leaves, kimchi, paper cups, a supermarket plastic bag, a phone lying face down and a small bluetooth speaker. Right: a fire pit with flames and a stack of firewood. Left: a beige dome tent glowing softly from inside and a beige hexa tarp with warm string lights and one hanging lantern. Empty low relax chairs with wooden armrests around. Gravel ground. Dark navy night sky with distant pine silhouettes, thin grill smoke rising into the open sky at the top center.

Style: flat 2D motion-graphic illustration, cel shading with 2-3 tones, large graphic shadow shapes, clean simplified silhouettes, no texture noise. Limited palette only: near-black navy #0B0D14, mid grey #8C918C, off-white #EDEBE6 highlights, and one violet accent #8E6CFF used sparingly. Low saturation, moody.

Shadows and dark areas are rendered as a regular grid of round halftone dots, like dot-matrix typography; lit areas stay flat.
```

## camp_dot_s2_v01.png

Inputs (ordered):
1. `Art/Renders/camp/camp_C1_hub_blockout_v01_0001.png`
2. `Art/Reference/camp/camp_ref_02.png`
3. `Art/Reference/camp/camp_ref_05.png`
4. `Art/Reference/keyvisual/sian2_keyvisual.png`

Prompt:

```text
Image 1 is a grey 3D blockout of my scene, seen from a first-person camera. Keep its exact camera angle, lens, horizon height, and the position, size and silhouette of every object. Replace the grey boxes with real objects as described below. Use the other attached photos only as reference for the look of the place and objects (and, if a poster-like graphic is attached, only for its color palette and texture, not its content). No readable text or letters anywhere, no logos, no people's faces. Wide 16:9 frame. Keep the top quarter of the frame relatively dark and simple.

Scene: a Korean auto-campsite at night, first-person view sitting low in a relax chair. Bottom center: a low charcoal brazier with a grill grate and pork belly slices, my right hand in a grey hoodie sleeve holding stainless tongs. Behind it: a low wooden roll table with stainless steel bowls, lettuce and perilla leaves, kimchi, paper cups, a supermarket plastic bag, a phone lying face down and a small bluetooth speaker. Right: a fire pit with flames and a stack of firewood. Left: a beige dome tent glowing softly from inside and a beige hexa tarp with warm string lights and one hanging lantern. Empty low relax chairs with wooden armrests around. Gravel ground. Dark navy night sky with distant pine silhouettes, thin grill smoke rising into the open sky at the top center.

Style: flat 2D motion-graphic illustration, cel shading with 2-3 tones, large graphic shadow shapes, clean simplified silhouettes, no texture noise. Almost monochrome palette: near-black #0B0D14, greys, off-white #EDEBE6, plus only the warm orange of real light sources. Low saturation, moody, high contrast.

Shadows and dark areas are rendered as a regular grid of round halftone dots, like dot-matrix typography; lit areas stay flat.
```


