# Font sources

All fonts are static files (one weight each), licensed under the SIL Open Font License 1.1. The licence text sits next to this file as `<Family>-OFL.txt`. The family name after `#` in `Resources/CountdownFonts.cs` is the name inside each file.

| File | Family | Used for | Source |
| :-- | :-- | :-- | :-- |
| `Inter-Light.ttf` | Inter | Thin | Inter 4.001 (`git-9221beed3`), https://github.com/rsms/inter. Same build as `Inter-Bold.ttf`, committed earlier. |
| `Inter-Bold.ttf` | Inter | Modern | Release v4.1, `Inter-4.1.zip`, file `extras/ttf/Inter-Bold.ttf`, https://github.com/rsms/inter/releases/tag/v4.1. Unchanged. |
| `Nunito-Black.ttf` | Nunito | Round | https://github.com/googlefonts/nunito at `8c6a9bb9732545b9ed53f29ec5e1ab0ff53c4e6f`, `fonts/variable/Nunito[wght].ttf`. Static instance at wght=900 made with fontTools `varLib.instancer`. |
| `PlayfairDisplay-SemiBold.ttf` | Playfair Display | Elegant | https://github.com/google/fonts at `ff5f6bca9517e1875f133deba6cc680c1212a936`, `ofl/playfairdisplay/PlayfairDisplay[wght].ttf` (built from https://github.com/aaronbell/Playfair-Display at `e9c6c4f9`). Static instance at wght=600 made with fontTools `varLib.instancer`. |
| `Caveat-Bold.ttf` | Caveat | Handwritten | https://github.com/googlefonts/caveat at `fc2a58c4d2ec864d8a2ab7e434f427b01dbe89e5`, `fonts/ttf/Caveat-Bold.ttf`. Unchanged. |
| `ChakraPetch-SemiBold.ttf` | Chakra Petch | Digital | https://github.com/google/fonts at `ff5f6bca9517e1875f133deba6cc680c1212a936`, `ofl/chakrapetch/ChakraPetch-SemiBold.ttf` (upstream https://github.com/m4rc1e/Chakra-Petch at `6176529d`). Name table edited, see below. |

## Changes to the files

- None are subset: all keep their full character sets.
- Nunito and Playfair Display are instances of variable fonts. Their name tables were rewritten so the family is `Nunito` / `Playfair Display` and the style `Regular` (the weight stays in the OS/2 table), and the typographic names (IDs 16, 17) were removed.
- Chakra Petch got the same name table change (family `Chakra Petch`, style `Regular`), so the family name is the same in every name ID that platforms read.
- Playfair Display declares the Reserved Font Name "Playfair Display". The instance is built from the unmodified font and keeps its name, as in the downloads Google Fonts offers; replace it with a renamed build if that is ever not acceptable.
