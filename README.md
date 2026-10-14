# Astral FX Library

Visual effects for tModLoader mods, taken out of the Lunatic Cultist Movset so other mods
can use them. The library adds nothing to the game by itself.

Shader sources live in `LunaticMovset-tools/Shaders/AstralFx`; `compile-shaders.ps1`
compiles them into `Assets/Effects`. Those tools are not part of this repository; only the
compiled `.fxc` files are kept here.

## Requirements

- [tModLoader](https://github.com/tModLoader/tModLoader) (Steam install) with its mod
  build targets (`tMLMod.targets`)
- .NET 8 SDK (the project targets `net8.0`)

## Building

`AstralFx.csproj` imports `tMLMod.targets` from
`C:\Program Files (x86)\Steam\steamapps\common\tModLoader`. If tModLoader is installed
elsewhere, edit that path in the `.csproj`. Then either clone the repository into
tModLoader's `ModSources` folder and use *Workshop > Develop Mods > Build + Reload* in the
game, or run `dotnet build`.

## Mod info

Defined in `build.txt`: internal name `AstralFx`, display name "Astral FX Library",
version 0.1, `side = Both`. `description.txt` holds the in-game description and
`Localization/en-US_Mods.AstralFx.hjson` the localization file.

## Project layout

```
AstralFx.cs          Mod class (empty: the library adds no content)
Graphics/            Procedural shapes, magic circle, sprite art, cosmic sky,
                     black hole renderer, player effects
Systems/             Shared screen distortion filter and gravitational lens
World/               Terrain carving
Assets/Effects/      Compiled shaders: CosmicSky, Distortion, Lens (.fxc)
Assets/Textures/     Star4.png
Localization/        hjson localization
```

## Using it from another mod

In the other mod's `build.txt`:

```
modReferences = AstralFx
```

and in its `.csproj`, next to the tMLMod.targets import:

```xml
<ItemGroup>
  <Reference Include="AstralFx">
    <HintPath>$(tMLPath)\..\ModSources\AstralFx\bin\Debug\net8.0\AstralFx.dll</HintPath>
    <Private>false</Private>
  </Reference>
</ItemGroup>
```

## What is in it

### Graphics/ProceduralTextures

Shapes generated in code instead of sprites, all white with premultiplied alpha so they
take their colour from the draw tint: `Disc`, `PhotonRing`, `DiskRing`, `Glow`, `Shell`,
`Band` (a beam), `Spike`. They are built at 256px, so they scale up cleanly.

```csharp
ProceduralTextures.Draw(ProceduralTextures.Glow, center, ProceduralTextures.Additive(color), 120f);
ProceduralTextures.DrawStretched(ProceduralTextures.Glow, at, glow, length, thickness, rotation);
ProceduralTextures.DrawTilted(ProceduralTextures.PhotonRing, at, glow, 200f, 0.3f, spin);
```

### Graphics/ProceduralFx

Whole effects built from those shapes: `DrawBeam` (a beam with a core and travelling
pulses), `DrawOrb` (a glowing sphere with optional flares), `DrawBlast` (an expanding
shockwave).

### Graphics/MagicCircle

An animated magic circle: two outer rings banded with rune ticks, nodes joined into a
star, and a counter-turning inner ring. One colour, or three (rings, lines, runes):

```csharp
MagicCircle.Draw(center, radius, CosmicPalette.Teal, CosmicPalette.Magenta, CosmicPalette.Gold, spin, opacity, points: 6);
```

It can draw straight to the screen or into a player's draw cache, by passing an emitter:

```csharp
MagicCircle.Draw(drawInfo.DrawDataCache.Add, center, radius, color, spin, opacity);
```

### Graphics/SpriteArt

How to draw a texture as a projectile: frames and frame rate, random variants, which way
the sprite points (`None`, `Velocity`, `VelocityUp`, `Spin`), rotation offset, scale, glow
or world light, tint, anchor and trail strength. Paths starting with `Terraria/` are the
game's own textures, so a vanilla item or projectile sprite can be used directly:

```csharp
SpriteArt.Root = "MyMod/Content/Assets/";   // once, for this mod's own textures
var art = new SpriteArt("Effects/Bolt") { Frames = 4, Facing = ArtFacing.VelocityUp, Glow = true };
var sword = SpriteArt.Item(ItemID.TrueExcalibur);
art.Draw(center, art.FrameFor(projectile.identity, age), art.RotationFor(velocity, rotation), Color.White, 1f);
```

### Graphics/CosmicSky

The drifting night sky: a violet nebula with magenta and teal clouds and twinkling stars.

`CosmicPalette` is the palette (`Void`, `Violet`, `Magenta`, `Teal`, `Star`, `Gold`, the
darker `Eclipse*`), `Nebula(offset)` a colour drifting through it and `Dust(i)` matching
dust ids.

`CosmicFill` paints the sky into sprites with the shader. The sprite's brightness becomes
the sky's shade and its brightest parts burn white:

```csharp
CosmicFill.Begin();                                         // restarts the sprite batch
CosmicFill.Draw(texture, position, null, Color.White, rotation, origin, scale);
CosmicFill.Shape(ProceduralTextures.Glow, center, Color.White, 80f);   // an orb of sky
CosmicFill.Beam(start, rotation, length, width, Color.White);          // a beam of sky
CosmicFill.End();                                           // back to the normal batch
```

`CosmicFill.Robe` paints only the pixels a sprite marks: pure blue pixels become sky and
pure green ones shimmering gold trim, each channel holding that pixel's shade, so a robe
keeps its mask, outline and folds. The same two passes work as an armor shader:

```csharp
GameShaders.Armor.BindShader(Type, new ArmorShaderData(
    ModContent.Request<Effect>("AstralFx/Assets/Effects/CosmicSky"), "FillPass"));
```

### Systems/DistortionSystem

One shared screen filter for every effect that warps space, since a filter can only show
one instance of itself. Effects register sources each tick:

```csharp
DistortionSystem.Add(center, radius, strength, DistortionKind.Swirl, progress, tint, glow, angle, length);
DistortionSystem.AddPulse(center, 320f, 30f, 20, color);    // a shockwave that runs by itself
DistortionSystem.KeepWarm();                                // hold the filter on this tick
```

Kinds: `Shockwave`, `Pinch`, `Bulge`, `Swirl`, `Ripple`, `Heat`, `Beam`. It also carries
screen brightness and inversion (`SetBrightness`, `SetInvert`).

### Systems/LensSystem

The gravitational lens, for black holes and rifts. One effect owns it at a time; an owner
that stops driving it loses it, so nothing can leave the screen warped:

```csharp
LensSystem.Drive(this, Projectile.Center, horizon, swirl);  // every tick while it lives
LensSystem.Release(this);                                   // when it ends
```

### Graphics/BlackHoleRenderer

A black hole drawn in three parts, so something can sit inside it: `DrawBehind`,
`DrawCore`, `DrawFront`, each taking the centre, the horizon radius, a clock and optional
disk colours.

### Graphics/PlayerFx

`HideVanillaBody()` hides every vanilla layer that draws the player's body, clothes and
worn accessories, for forms that draw their own body. `Trail` records the path travelled
and `DrawAfterimages` fades copies of a sprite along it.

### World/TileCarver

Carving terrain: `CarveCircle` (with or without dropping the blocks) and the budget that
keeps a big carve from freezing the game.
