using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Graphics.Effects;
using Terraria.Graphics.Shaders;
using Terraria.ModLoader;

namespace AstralFx.Systems
{
	// The gravitational lens: a screen filter that bends what is behind a point, for black
	// holes, singularities and rifts. One effect owns it at a time, since a screen filter
	// can only show one instance of itself.
	//
	// A mod drives it every tick while its effect lives:
	//   LensSystem.Drive(this, center, horizon, swirl);
	// and lets it go when the effect ends:
	//   LensSystem.Release(this);
	// The owner is any object, usually the projectile driving it; a lens whose owner stops
	// driving it is dropped by itself after a tick, so an effect that vanishes without
	// dying (leaving the world, say) cannot leave the screen warped.
	public class LensSystem : ModSystem
	{
		public const string FilterName = "AstralFx:Lens";

		private static object owner;
		private static bool driven;
		private static bool available;

		public static bool Taken => owner != null;

		public override void Load()
		{
			if (Main.dedServ)
			{
				return;
			}

			try
			{
				Asset<Effect> lens = ModContent.Request<Effect>("AstralFx/Assets/Effects/Lens", AssetRequestMode.ImmediateLoad);
				Filters.Scene[FilterName] = new Filter(new ScreenShaderData(lens, "LensPass"), EffectPriority.VeryHigh);
				available = true;
			}
			catch (Exception exception)
			{
				// The effect still works without the warp, so a driver that rejects the
				// shader must not take the mod down with it.
				Mod.Logger.Warn("Lens shader unavailable: " + exception.Message);
				available = false;
			}
		}

		public override void Unload()
		{
			owner = null;
			available = false;
		}

		// horizon is the radius of the hole in world pixels, swirl how much the light is
		// dragged around it, elevation how far the disk is tilted (0 flat, 1 face on).
		public static bool Drive(object holder, Vector2 center, float horizon, float swirl, float elevation = 0.2f, float opacity = 1f)
		{
			if (!available || Main.dedServ || (owner != null && owner != holder))
			{
				return false;
			}

			Filter filter = Filters.Scene[FilterName];

			if (filter == null)
			{
				return false;
			}

			if (!filter.IsActive())
			{
				Filters.Scene.Activate(FilterName, center);
			}

			owner = holder;
			driven = true;

			filter.GetShader()
				.UseIntensity(horizon)
				.UseProgress(0f)
				.UseDirection(new Vector2(swirl, elevation))
				.UseOpacity(opacity)
				.UseTargetPosition(center);

			return true;
		}

		public static void Release(object holder)
		{
			if (owner != holder)
			{
				return;
			}

			owner = null;
			driven = false;

			if (!Main.dedServ && Filters.Scene[FilterName] is Filter filter && filter.IsActive())
			{
				Filters.Scene.Deactivate(FilterName);
			}
		}

		// An owner that stops driving the lens loses it, so nothing can leave it on.
		public override void PostUpdateEverything()
		{
			if (owner != null && !driven)
			{
				Release(owner);
			}

			driven = false;
		}
	}
}
