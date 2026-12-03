# Primera prueba de personaje

El guardia de depósito parte de una referencia digital original generada con la herramienta integrada de ImageGen el 26 de noviembre de 2026. La referencia tiene 1024 × 1536 y canal alfa. SHA-256 `96ce194a6dbb019b89d9de6f2e72a7e2af8e827172b24008175bb140b8d476ce`. [Referencia frontal](DepotGuard-reference.png)

Prompt usado en ImageGen

> Create one original photorealistic full-body 3D sculpt reference cutout for the video game Operation Heist. Orthographic straight-on front view of a single fictional adult Bolivian depot night security employee, age about 44, 1.77m average stocky build, dark brown short cropped hair with a slight receding hairline, broad cheekbones with a faint asymmetric cheek dimple, brown eyes, light stubble, calm focused neutral expression. Grounded ordinary civilian workplace appearance. Uniform: washed slate-blue cotton work jacket with a stand collar, a narrow faded teal sewn stitch stripe across the lower sleeve, matte charcoal utility trousers, and dark worn leather work boots with scuffed toes. Natural fine cotton weave, mild wrinkling at hips and forearms. No weapons, helmet, military vest, gloves, logos, badge lettering, text, theatrical makeup, polished specular skin, or resemblance to a known character or celebrity. Neutral A-pose for rigging, arms held about 30 degrees from the torso, elbows straight and relaxed, visibly separate hands, fingers naturally separated slightly, straight stable legs separated about 20 cm, boots flat oriented forward. Entire figure from top of hair to boot soles inside the frame, balanced generous transparent margins, no floor shadow, foreground centered, diffuse neutral studio light, subtle skin texture and realistic human anatomy. Single straight-on view only; no panels, no multiview, no inset, no diagrams. Realistic casting and wardrobe fitting photo, strictly transparent background with true alpha.

La empleada de banco cuenta con una segunda referencia original de ImageGen en pose neutra. SHA-256 `57308601df60d13c183e6abddb25241fd4c7cd8a8674aadc6638dfa87b956ba1`. [Referencia frontal](BankClerk-reference.png)

Prompt usado en ImageGen

> Photorealistic full-body front orthographic character reference for original video game Operation Heist, single fictional 51-year-old Bolivian bank operations clerk, woman, warm medium-brown skin, confident straight-backed stance, slightly square jaw, prominent brows, naturally textured skin with faint smile lines and age-appropriate details, dark hair with a few silver strands pinned into a compact low bun. Distinct everyday working wardrobe: ink-blue fine herringbone tailored jacket with mildly creased elbows and dark covered buttons, matte soft lavender button-front blouse, charcoal straight-leg wool trousers slightly broken at the instep, modest black work loafers, and a small unlettered rectangular work ID clipped close to the left lapel. Fabric fits realistically and varies by piece. Neutral calm expression, natural face and hands, no airbrushing. A-pose for modeling, arms angled 25 to 30 degrees down and outward, fingers loosely apart and framed clearly, upright straight legs about 20 cm apart, both feet flat facing front. Entire hair, hands and feet visible with about 7% margin. Neutral soft uniform studio lighting. One centered character in one view, no props, no signage, no logos, no text, no existing game character or celebrity likeness. Genuine transparent background with alpha and no floor shadow. Photographic wardrobe fitting and anatomical reference, no glamour styling or stylization.

## Prueba de animación

El script [BuildDepotGuardMotion.py](../../../Tools/ArtProduction/BuildDepotGuardMotion.py) genera un esqueleto de prueba de 21 huesos, tres clips originales y un archivo de edición Blender. Los clips cubren reposo atento, giro de observación en el sitio y marcha. La marcha de referencia avanza virtualmente a 0,988 m/s para comprobar el pie de apoyo en Blender. Los FBX son animaciones en el sitio y se exportaron a 30 fps. Unity 6000.5.6f1 importó y reprodujo los tres FBX y creó un Avatar humanoide válido a partir de los 21 huesos en un proyecto aislado. Queda pendiente comprobar la deformación y los movimientos sobre el personaje con malla, materiales y pesos. [Medición de Blender](DepotGuardMotion.json) · [Registro de Unity](UnityMotionImport.txt)

El entorno de Hunyuan está instalado con el origen de Tencent fijado en `f8db630` y PyTorch 2.15.0 CPU en `%LOCALAPPDATA%/OperationHeist/Hunyuan3D`. Los pesos `f90a0f7` se cargan desde `D:/Hunyuan3D-2mini-Turbo`. Blender portable 4.5.17 LTS, verificado con el SHA-256 oficial, está en `%LOCALAPPDATA%/OperationHeist/ArtTools/blender-4.5.17-windows-x64`.

La copia editable y los FBX de esta prueba se guardaron en `D:/ae/OH_ArtProduction_20261126/Motion`. [Referencias de CampaignArt en las escenas](MountedCampaignArt.tsv)

## Receta de la primera malla

La inferencia local de extremo a extremo exportó un GLB y un OBJ en CPU. El GLB trae un componente cerrado, 6.371 vértices y 12.742 triángulos. La generación tomó 502,7 segundos después de cargar los pesos. El SHA-256 del GLB es `c59b7c2fa725602f4a09274c6a964a70d527cba0aeb92085e9a5a86836283e28`. [Datos de generación](DepotGuard.json) · [Vista frontal de la malla inicial](DepotGuard-frontal.png)

Blender escaló esta prueba a 1,77 m y asignó pesos automáticos a los 6.371 vértices. El archivo editable contiene el esqueleto y los tres clips. En las vistas frontal, lateral, trasera y tres cuartos se distingue la silueta, pero todavía se deben reconstruir rostro, manos y pliegues, preparar UV y materiales y ajustar manualmente los pesos de las articulaciones. [Datos de deformación](DepotGuardRigPreview.json) · [Ensayo de marcha con malla](DepotGuardRigPreview-three-quarter.png)

El FBX de la malla con marcha se importó en el mismo proyecto aislado de Unity. El motor encontró los 21 huesos y los 6.371 vértices y comprobó que la malla se deforma con el clip. La prueba cubre el formato y el movimiento de la malla prototipo. La aceptación visual del personaje final y el montaje en escena quedan pendientes. [Validación de Unity](UnityMotionImport.txt)

La salida de trabajo está en `D:/ae/OH_ArtProduction_20261126/GuardMesh` e incluye `DepotGuard.glb` y `DepotGuardRigPreview.blend`. El guardia sigue fuera de `Assets` durante el refinamiento. La siguiente receta restablece la malla inicial a partir de la referencia ya guardada.

```powershell
$python = Join-Path $env:LOCALAPPDATA 'OperationHeist/Hunyuan3D/venv/Scripts/python.exe'
$reference = 'Docs/QA/CampaignArt-2026-11-26/DepotGuard-reference.png'
& $python Tools/ArtProduction/GenerateHunyuanCpu.py --weights D:/Hunyuan3D-2mini-Turbo --image $reference --out D:/ae/OH_ArtProduction_20261126/GuardMesh --steps 4 --resolution 72 --seed 26112026 DepotGuard
```
