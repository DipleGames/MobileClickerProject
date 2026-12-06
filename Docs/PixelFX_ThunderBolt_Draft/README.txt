PixelFX Thunder Bolt comparison draft

Source: https://github.com/patch-gg/pixelfx
Revision: 5294518ce7c72e48b6100a744596e0acf57f2826
Effect: src/fx/lightning/lightning-strike.js; default options, seed 5.
The separate ThunderBolt_Impact_PixelFX assets use src/fx/lightning/zap-hit.js
with its default options from the same checkout and license.
ThunderBolt_RingImpact assets use src/fx/impacts/crit-hit.js with palette
#07132b, #0a305c, #125c9c, #168ed1, #32c6ed, #78edff, #c8faff, #ffffff.
The effect uses shared PixelFX modules; the copied source is for reference,
and the full checkout is at D:/PixelFX. See the included license and notices.

lightning-strike.png: transparent sprite sheet, 2640 x 2376 pixels.
lightning-strike.json: 91 frames, 240 x 264 pixels, 11 columns, 30 fps.
contact.png: sampled frames with a background for visual comparison.
The sprite sheet is an unconnected draft; Unity slicing and animation have not
been set up. The strike occurs approximately 0.76 seconds after it starts.
