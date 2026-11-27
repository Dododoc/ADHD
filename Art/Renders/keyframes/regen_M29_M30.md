# 냉장고 다시 뽑기: M29 → M30 (11/28)

냉장고를 Blender에서 다시 만들어 회색 렌더 · 콘티가 바뀌었다. 편집이 아니라 새로 생성한다.
**M29를 먼저** 뽑는다 (M30이 M29를 4번째 첨부로 씀).

뽑기 전에: 지금 있는 `mart/styled/M29_M6-2_start.png`, `mart/styled/M30_M6-2_end.png`를 `_b3`을 붙여 이름을 바꿔 둔다.

## M29 · M6-2 start

첨부 (순서대로)
1. `Art/Renders/keyframes/mart/M6-2_start.png`
2. `Art/Renders/conti/M6-2_start.png`
3. `Art/Renders/keyframes/mart/styled/M01_S1-1_end.png`

저장: `Art/Renders/keyframes/mart/styled/M29_M6-2_start.png`

프롬프트

```
Image 1 is a grey 3D render of my scene from a first-person camera. Keep its exact camera angle, composition, and the position, size and shape of every object. Do not add or remove any object. What the scene shows: A close view into a tall, brightly lit glass-door drink fridge: dark door frames with long silver handles, deep shelves packed four rows deep with drinks (navy cans, silver cans, red cans, white bottles), a white price strip with small orange tags along each shelf edge. In the middle section at eye level is one single row of orange cans with a cream cat face; all other cans are plain with no faces or pictures. Render it as a stylized low-poly 3D scene with the look of a cinematic indie adventure game: simple faceted geometry, each object shaded with only a few broad blocks of colour, semi-flat shading with soft gradients coming from the lights, no outlines, no line art, no surface textures, no reflections on the floor, no small printed details on packages or labels. It is mid-afternoon inside a large supermarket with every light switched on. The floor is a pale warm grey and must never be blue, navy or dark; shelves, counters and walls are off-white and light grey. Contrast comes from colour and from small crisp slate-blue shadows under shelves and objects, not from darkening the room. Wherever the ceiling is visible it is deep navy with bright white light strips, and wherever the butcher counter is visible its back wall is a calm muted orange, lit only softly by its three hanging lamps: the light cones are faint and the wall is never brighter or more saturated than the orange labels and cartons, so it does not pull the eye away from the rest of the store. Colours are rich but slightly muted: saturated orange on labels and cartons, clear red, deep red meat, against navy, slate blue and off-white. People are simplified low-poly figures seen from the back or side, with no facial features. No hands or body parts are visible. No readable text except the clock "15:02" and the "1+1" sign if they are visible. Image 2 is a rough colour sketch of the same frame: use it only to know which objects are dark, light, orange or red, and where stains, labels and screens are; ignore its drawing style. Image 3 is a finished frame of the same place in the final look: match its rendering style, colours, lighting and the look of every object that appears in both (including the shopping cart and my hands), but keep the composition of image 1. Widescreen 16:9, like a film still.
Output specification: high quality, 2560x1440 pixels, widescreen 16:9. Use the largest available native output size; do not stretch the composition.
```

## M30 · M6-2 end

첨부 (순서대로)
1. `Art/Renders/keyframes/mart/M6-2_end.png`
2. `Art/Renders/conti/M6-2_end.png`
3. `Art/Renders/keyframes/mart/styled/M01_S1-1_end.png`
4. `Art/Renders/keyframes/mart/styled/M29_M6-2_start.png`

저장: `Art/Renders/keyframes/mart/styled/M30_M6-2_end.png`

프롬프트

```
Image 1 is a grey 3D render of my scene from a first-person camera. Keep its exact camera angle, composition, and the position, size and shape of every object. Do not add or remove any object. What the scene shows: A close view into a tall, brightly lit glass-door drink fridge: dark door frames with long silver handles, deep shelves packed four rows deep with drinks (navy cans, silver cans, red cans, white bottles), a white price strip with small orange tags along each shelf edge. In the middle section at eye level is one single row of orange cans with a cream cat face; all other cans are plain with no faces or pictures. The can is a 355 ml drink can: orange body with a navy band at the top and at the bottom, a cream cat face (pointed ears, two dark eyes, a small pink nose) printed in the middle and two small paw prints, a silver top with a pull tab. Render it as a stylized low-poly 3D scene with the look of a cinematic indie adventure game: simple faceted geometry, each object shaded with only a few broad blocks of colour, semi-flat shading with soft gradients coming from the lights, no outlines, no line art, no surface textures, no reflections on the floor, no small printed details on packages or labels. It is mid-afternoon inside a large supermarket with every light switched on. The floor is a pale warm grey and must never be blue, navy or dark; shelves, counters and walls are off-white and light grey. Contrast comes from colour and from small crisp slate-blue shadows under shelves and objects, not from darkening the room. Wherever the ceiling is visible it is deep navy with bright white light strips, and wherever the butcher counter is visible its back wall is a calm muted orange, lit only softly by its three hanging lamps: the light cones are faint and the wall is never brighter or more saturated than the orange labels and cartons, so it does not pull the eye away from the rest of the store. Colours are rich but slightly muted: saturated orange on labels and cartons, clear red, deep red meat, against navy, slate blue and off-white. People are simplified low-poly figures seen from the back or side, with no facial features. My right hand holds a drink can at chest height. Simple low-poly hands with a flat skin tone and grey hoodie sleeves, no outlines, not cartoonish, no rings or watch, natural hand size from a first-person view. No readable text except the clock "15:02" and the "1+1" sign if they are visible. Image 2 is a rough colour sketch of the same frame: use it only to know which objects are dark, light, orange or red, and where stains, labels and screens are; ignore its drawing style. Image 3 is a finished frame of the same place in the final look: match its rendering style, colours, lighting and the look of every object that appears in both (including the shopping cart and my hands), but keep the composition of image 1. Image 4 is the first frame of this same shot: match it exactly except for the camera change. Widescreen 16:9, like a film still.
Output specification: high quality, 2560x1440 pixels, widescreen 16:9. Use the largest available native output size; do not stretch the composition.
```
