# Vertical Slice GDD: 3v3 HD-2D Tag Fighter ("THE DON" vs. "THE TSAR")

## 1. Decisiones Técnicas Bloqueadas
* **Formato:** 3v3 Tag-Team (estilo *Marvel vs. Capcom 3* con lectura clara y Guard Gauge estilo *Street Fighter Alpha 3*).
* **Estilo Visual:** **HD-2D Ilustrado** (referencia: [SFA_final.avif](../references/SFA_final.avif)) — siluetas geométricas limpias, sombreado cel-shaded pictórico en 1080p nativo, iluminación 2D en URP.
* **Motor:** **Unity 6 (`6000.6.0f1`)** con URP 2D + **Unity MCP (`com.coplaydev.unity-mcp`)**.
* **Plataformas:** Steam (Windows Standalone) + Browser Online (WebGL/WASM).
* **Vertical Slice Roster:** 2 luchadores completos seleccionables en equipos 3v3 (permitiendo selecciones mixtas/espejo con 6 paletas y 3 Assists α/β/γ distintos por luchador para probar 100% del sistema Tag/Assist/DHC/Snapback).

> **Blindaje Legal:** Ambos luchadores se diseñan como caricaturas satíricas transformativas estilizadas con nombres paródicos ("The Don", "The Tsar"), cero logos reales registrados y voces originales de actores/imitadores (sin clonación de voz con IA).

---

## 2. Reglas de Combate 3v3 (60 FPS Determinísticos)

### 2.1 Botones y Entradas
| Botón | Función |
| :--- | :--- |
| `L` | Ataque Ligero (3–5f startup) |
| `M` | Ataque Medio (6–9f startup) |
| `H` | Ataque Pesado (10–14f startup) |
| `S` | **Special / Launcher** (lanza al rival al aire; en el aire realiza *Air Exchange / Spike*) |
| `A1` | Llamar Assist 1 (pulsación corta) / **Hard Tag** a Slot 2 (mantener 15f) |
| `A2` | Llamar Assist 2 (pulsación corta) / **Hard Tag** a Slot 3 (mantener 15f) |
| `L+M` | Dash instantáneo (suelo y aire) / Pushblock (*Advancing Guard*) en guardia |
| `236 + A1/A2` | **Snapback** (1 barra Super: expulsa al personaje rival activo y fuerza cambio) |
| `L+M+H+S` | **Factor Viral (X-Factor)** — 1 vez por partida; potencia daño/velocidad y escala duración según aliados caídos (10s / 15s / 20s) |

### 2.2 Sistemas Tag-Team y Medidores
* **Vida Recuperable (Red Health):** 30% del daño recibido queda como barra roja que se regenera mientras el personaje descansa en banca.
* **Guard Gauge (SFA3):** Bloquear consecutivamente reduce la barra de guardia; al llegar a 0 produce *Guard Crush* (30f de vulnerabilidad).
* **Super Meter (Niveles 1–5):** Se comparte entre los 3 integrantes del equipo. Permite **Hyper Combos Nv.1 / Nv.3**, **Alpha Counter / Crossover Counter** (1 barra) y **Delayed Hyper Combo (DHC)** cancelando un Hyper de un personaje en el Hyper del siguiente compañero.
* **Escalado de Combo y Hitstun Decay:** Reducción progresiva de daño (mínimo 20% en normales, 35% en Hypers) y límite de 1 *Wall Bounce* + 1 *Ground Bounce* por combo para evitar infinitos.

---

## 3. Fichas de Luchadores (Vertical Slice)

### 3.1 Fighter 01: "THE DON" (Parodia de Donald Trump)
* **Arquetipo:** Zoner / Powerhouse Bruiser.
* **Stats:** Vida `1,050,000` | Velocidad de caminar: Media-Baja | Air Dash: No (compensado con *Super Armor* en pesados y control de proyectiles).
* **Normales Clave:**
  * `5L` Jab rápido de puño | `5M` Golpe de antebrazo con traje | `5H` Embestida de hombro (1 hit armor) | `5S` Uppercut dorado (*Launcher*).
  * `2L` Patada baja | `2M` Barrido de corbata roja (gran alcance) | `2H` Pisada sísmica (*Sweep*).
  * `6H` **Executive Order** (*Overhead* con mazo dorado).
* **Especiales:**
  * `236 + L/M/H` **Media Blast:** Proyectil rápido de ondas/titulares (L: recto rápido, M: diagonal ascendente, H: doble proyectil).
  * `623 + L/M/H` **The Great Wall:** Erige un bloque dorado vertical frente a él (absorbe proyectiles, golpea y eleva si conecta cerca).
  * `214 + L/M/H` **You're Fired!:** Carga frontal señalando con el dedo; tiene *Super Armor* en versión H y causa **Wall Bounce**.
  * `421 + L/M/H` **Tower Press:** Salto pesado que cae con golpe aplastante (*Ground Bounce*).
* **Assists (3v3):**
  * **α (Alpha):** *Media Blast (L)* — Proyectil de control neutral.
  * **β (Beta):** *The Great Wall (M)* — Escudo anti-proyectiles y antiaéreo cercano.
  * **γ (Gamma):** *You're Fired! (H)* — Extensor de combo con *Wall Bounce*.
* **Hyper Combos:**
  * **Nv.1 (`236 + 2 Atk`):** *Prime Time Barrage* — Ráfaga de 15 impactos de haces/proyectiles horizontales.
  * **Nv.1 (`214 + 2 Atk`):** *Chopper Flyby* — Pasa colgado de escalera aérea golpeando toda la pantalla (ideal para DHC).
  * **Nv.3 (`623 + 2 Atk`):** *EXECUTIVE OVERRIDE* — Ultimate cinemático: congela pantalla, cae un sello gigante "APPROVED" desde el cielo con explosión dorada.

---

### 3.2 Fighter 02: "THE TSAR" (Parodia de Vladimir Putin)
* **Arquetipo:** Rushdown Táctico / Grappler de Judo & Sambo.
* **Stats:** Vida `980,000` | Velocidad: Alta | Air Dash: 8 direcciones corto + *Tactical Roll*.
* **Normales Clave:**
  * `5L` Golpe de palma rápido | `5M` Patada lateral marcial | `5H` Giro de talón pesado | `5S` Lanzamiento de judo ascendente (*Launcher*).
  * `2L` Golpe bajo rápido | `2M` Barrido de tobillo | `2H` Barrido deslizante táctico.
  * `j.2H` **Siberian Stomp** (caída rápida que rebota en bloqueo).
* **Especiales:**
  * `236 + L/M/H` **Ippon Slam (Command Grab / Strike):** L: agarre cercano veloz; M: avance corto + derribo con **Ground Bounce**; H: *Parry/Counter* contra golpes físicos.
  * `214 + L/M/H` **Tactical Roll:** Rodada evasiva con follow-ups (`L`: golpe bajo, `M`: overhead, `H`: agarre).
  * `623 + L/M/H` **Winter Uppercut:** Antiaéreo marcial con invulnerabilidad inicial (frames 1–7) y estela de escarcha.
  * `22 + L/M/H` **Kodiak Charge:** Llama una embestida rápida de oso estilizado HD-2D a nivel del suelo (presión/mixup).
* **Assists (3v3):**
  * **α (Alpha):** *Kodiak Charge (M)* — Presión horizontal y *blockstun*.
  * **β (Beta):** *Winter Uppercut (H)* — Antiaéreo invulnerable ("get off me").
  * **γ (Gamma):** *Ippon Ground Slam (L)* — Golpe OTG (*Off The Ground*) que extiende combos.
* **Hyper Combos:**
  * **Nv.1 (`236 + 2 Atk`):** *Red Square Rush* — Cadena relámpago de 18 golpes de Sambo terminando en proyección.
  * **Nv.1 (`214 + 2 Atk`):** *Arctic Shockwave* — Pisotón que levanta pilares de hielo secuenciales por el suelo (excelente DHC).
  * **Nv.3 (`623 + 2 Atk`):** *IRON CURTAIN* — Ultimate cinemático: agarre inbloqueable de corto alcance, secuencia aérea de judo sobre cielo rojo invernal e impacto sísmico.

---

## 4. Escenario 01 (Vertical Slice): "Global Summit Press Hall"
* **Capas HD-2D (5 capas con paralaje):**
  1. `BG_01_Sky`: Ventanales panorámicos con skyline nocturno/atardecer y focos móviles.
  2. `BG_02_StageMid`: Banderas estilizadas paródicas, estrado central y pantallas gigantes LED (muestran en vivo el contador de combos y "SUPER!").
  3. `BG_03_Crowd`: Periodistas y fotógrafos animados en bucle; disparan flashes de cámara sincronizados con cada `Heavy Hit` o `Super`.
  4. `BG_04_Floor`: Alfombra roja / madera pulida con reflejo suave y marcas de límite de esquina (*Corner Bounds*).
  5. `FG_05_Lighting`: Vignette cinematográfica, motas de polvo iluminadas y partículas de flashes en primer plano.

---

## 5. Especificación de Pipeline HD-2D Ilustrado (Blender -> Unity 6)

| Parámetro | Estándar Obligatorio |
| :--- | :--- |
| **Resolución de diseño** | `1920 × 1080` (16:9), cámara ortográfica. |
| **Celda de sprite por frame** | `640 × 640 px` (altura del personaje en idle: **480–520 px**; margen para efectos y armas). |
| **Pivote obligatorio** | `Bottom-Center (0.5, 0.08)` fijo en todos los frames para cero desplazamiento fantasma. |
| **Dirección visual** | Sombreado angular plano (3–4 tonos duros, sin degradados suaves 3D), grano pictórico sutil y contorno limpio estilo [SFA_final.avif](../references/SFA_final.avif). |
| **Animación base en Blender** | Keyframes escalonados (*Constant* / 12–15 dibujos por segundo efectivos con *holds* en 60fps), poses extremas de anticipación y *smear frames* en golpes pesados. |
| **Texturas y Memoria WebGL** | Sprite Atlas máx. `4096 × 4096` por paquete de animaciones, compresión **ASTC / DXT5 + Crunch** y carga asíncrona con **Unity Addressables** (solo carga los 6 personajes activos del match). |
| **Paletas Alternativas (6 colores)** | Máscara RGBA (`ID Map` por zonas: piel, traje, corbata/acento, cabello) + Shader URP 2D `CharacterPaletteSwap.shadergraph` para 6 colores sin multiplicar VRAM. |

### Nomenclatura Estándar de Archivos de Sprites
```text
ArtSource/Characters/<CharId>/
  ├── Blender/<CharId>_Rig.blend
  ├── Renders/<AnimName>/<CharId>_<AnimName>_0001.png
  └── Exports/<CharId>_<Group>_Sheet.png + FrameData.json
```
*Grupos de animaciones por luchador (~48 animaciones / ~300 frames únicos):* `01_Locomotion`, `02_Normals`, `03_Throws`, `04_DefenseDamage`, `05_Specials`, `06_HypersTag`, `07_PersonalityUI`.
