using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;

namespace AstralFx.Graphics
{
	// Helpers for draw layers that replace the player with something else: a transformed
	// body, a possessed shape, a ghost.
	public static class PlayerFx
	{
		// Hides every vanilla layer that draws the player's body, clothes and the
		// accessories worn on them, so a form can draw its own body instead. Called from
		// a ModPlayer's HideDrawLayers.
		public static void HideVanillaBody()
		{
			PlayerDrawLayers.ArmOverItem.Hide();
			PlayerDrawLayers.HandOnAcc.Hide();
			PlayerDrawLayers.BladedGlove.Hide();
			PlayerDrawLayers.ProjectileOverArm.Hide();
			PlayerDrawLayers.Skin.Hide();
			PlayerDrawLayers.Leggings.Hide();
			PlayerDrawLayers.Shoes.Hide();
			PlayerDrawLayers.Robe.Hide();
			PlayerDrawLayers.SkinLongCoat.Hide();
			PlayerDrawLayers.ArmorLongCoat.Hide();
			PlayerDrawLayers.Torso.Hide();
			PlayerDrawLayers.Head.Hide();
			PlayerDrawLayers.HeadBack.Hide();
			PlayerDrawLayers.HairBack.Hide();
			PlayerDrawLayers.FaceAcc.Hide();
			PlayerDrawLayers.NeckAcc.Hide();
			PlayerDrawLayers.WaistAcc.Hide();
			PlayerDrawLayers.BackAcc.Hide();
			PlayerDrawLayers.OffhandAcc.Hide();
			PlayerDrawLayers.FrontAccBack.Hide();
			PlayerDrawLayers.FrontAccFront.Hide();
			PlayerDrawLayers.Wings.Hide();
			PlayerDrawLayers.Tails.Hide();
			PlayerDrawLayers.Shield.Hide();
			PlayerDrawLayers.SolarShield.Hide();
			PlayerDrawLayers.Backpacks.Hide();
			PlayerDrawLayers.BalloonAcc.Hide();
			PlayerDrawLayers.JimsCloak.Hide();
			PlayerDrawLayers.ForbiddenSetRing.Hide();
			PlayerDrawLayers.LeinforsHairShampoo.Hide();
			PlayerDrawLayers.Carpet.Hide();
			PlayerDrawLayers.PortableStool.Hide();
			PlayerDrawLayers.EyebrellaCloud.Hide();
			PlayerDrawLayers.BeetleBuff.Hide();
			PlayerDrawLayers.CaptureTheGem.Hide();
			PlayerDrawLayers.IceBarrier.Hide();
		}

		// The last positions of something, for afterimages. Record once a tick and the
		// trail follows the path travelled rather than the current velocity.
		public sealed class Trail
		{
			private readonly Vector2[] points;
			private int next;
			private int filled;

			public Trail(int length)
			{
				points = new Vector2[length];
			}

			public int Length => points.Length;

			// From newest (0) to oldest.
			public Vector2 this[int age] => points[((next - 1 - age) % points.Length + points.Length) % points.Length];

			public bool Has(int age) => age < filled;

			public void Record(Vector2 point)
			{
				points[next] = point;
				next = (next + 1) % points.Length;
				filled = System.Math.Min(filled + 1, points.Length);
			}

			public void Clear()
			{
				next = 0;
				filled = 0;
			}
		}

		// Fading copies of a sprite along a trail, oldest first so the newest sits on top.
		// spacing draws every nth recorded point, opacity is the strength of the first
		// copy, and the copies fade to nothing along the way.
		public static void DrawAfterimages(Trail trail, Texture2D texture, Rectangle source, Vector2 offset, Color color, float rotation, Vector2 origin, float scale, SpriteEffects effects, float opacity = 0.4f, int spacing = 4, System.Action<DrawData> emit = null)
		{
			if (trail == null)
			{
				return;
			}

			emit ??= Main.EntitySpriteDraw;
			int steps = trail.Length / spacing;

			for (int i = steps - 1; i >= 1; i--)
			{
				int age = i * spacing;

				if (!trail.Has(age))
				{
					continue;
				}

				float fade = (1f - i / (float)steps) * opacity;
				Vector2 position = trail[age] + offset - Main.screenPosition;
				position = new Vector2((int)position.X, (int)position.Y);
				emit(new DrawData(texture, position, source, color * fade, rotation, origin, scale, effects, 0f));
			}
		}
	}
}
