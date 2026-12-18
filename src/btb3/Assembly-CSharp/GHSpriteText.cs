using System.Text;
using UnityEngine;

public class GHSpriteText : SpriteText
{
	public bool truncatedOnLeft = true;

	protected float cursorWidth;

	protected float cursorHeight;

	public float CursorWidth => cursorWidth;

	public float CursorHeight
	{
		get
		{
			if (cursorHeight == 0f)
			{
				return characterSize;
			}
			return cursorHeight;
		}
	}

	protected override void DoSingleLineTruncation()
	{
		if (truncatedOnLeft)
		{
			StringBuilder stringBuilder = new StringBuilder();
			string text = displayString;
			float num = ((!maxWidthInPixels) ? maxWidth : (maxWidth * worldUnitsPerScreenPixel));
			for (int num2 = text.Length - 1; num2 >= 0; num2--)
			{
				num -= spriteFont.GetAdvance(text[num2]) * worldUnitsPerTexel * characterSpacing;
				if (num < 0f)
				{
					break;
				}
				stringBuilder.Insert(0, text[num2]);
			}
			displaySB = stringBuilder;
		}
		else
		{
			base.DoSingleLineTruncation();
		}
	}

	protected override void Layout_Single_Line()
	{
		if (spriteFont == null)
		{
			return;
		}
		Vector3 zero = Vector3.zero;
		float num = (float)spriteFont.PixelSize * worldUnitsPerTexel;
		float num2 = (cursorWidth = (totalWidth = spriteFont.GetWidth(displayString) * worldUnitsPerTexel * characterSpacing));
		cursorHeight = characterSize;
		zero = (topLeft = GetStartPos_SingleLine(num, num2));
		bottomRight = new Vector3(topLeft.x + num2, topLeft.y - num, 0f);
		Layout_Line(zero, displayString, 0);
		if (displayString.Length < capacity)
		{
			for (int i = displayString.Length; i < capacity; i++)
			{
				ref Vector3 reference = ref vertices[i * 4];
				reference = Vector3.zero;
				ref Vector3 reference2 = ref vertices[i * 4 + 1];
				reference2 = Vector3.zero;
				ref Vector3 reference3 = ref vertices[i * 4 + 2];
				reference3 = Vector3.zero;
				ref Vector3 reference4 = ref vertices[i * 4 + 3];
				reference4 = Vector3.zero;
			}
		}
	}

	protected override void Layout_Multiline(string[] lines)
	{
		float[] array = new float[lines.Length];
		float num = 0f;
		Vector3 vector = Vector3.zero;
		int num2 = 0;
		float num3 = lineSpaceSize - characterSize;
		float num4 = characterSize * (float)lines.Length + num3 * ((float)lines.Length - 1f);
		for (int i = 0; i < lines.Length; i++)
		{
			array[i] = spriteFont.GetWidth(lines[i]) * worldUnitsPerTexel * characterSpacing;
			if (num < array[i])
			{
				num = array[i];
			}
		}
		totalWidth = num;
		cursorWidth = array[lines.Length - 1];
		cursorHeight = num4;
		switch (anchor)
		{
		case Anchor_Pos.Upper_Left:
			vector = (topLeft = new Vector3(0f, 0f, offsetZ));
			bottomRight = new Vector3(num, 0f - num4, offsetZ);
			break;
		case Anchor_Pos.Upper_Center:
			vector = (topLeft = new Vector3(num * -0.5f, 0f, offsetZ));
			bottomRight = new Vector3(num * 0.5f, 0f - num4, offsetZ);
			break;
		case Anchor_Pos.Upper_Right:
			vector = (topLeft = new Vector3(0f - num, 0f, offsetZ));
			bottomRight = new Vector3(0f, 0f - num4, offsetZ);
			break;
		case Anchor_Pos.Middle_Left:
			vector = (topLeft = new Vector3(0f, num4 * 0.5f, offsetZ));
			bottomRight = new Vector3(num, num4 * -0.5f, offsetZ);
			break;
		case Anchor_Pos.Middle_Center:
			vector = (topLeft = new Vector3(num * -0.5f, num4 * 0.5f, offsetZ));
			bottomRight = new Vector3(num * 0.5f, num4 * -0.5f, offsetZ);
			break;
		case Anchor_Pos.Middle_Right:
			vector = (topLeft = new Vector3(0f - num, num4 * 0.5f, offsetZ));
			bottomRight = new Vector3(0f, num4 * -0.5f, offsetZ);
			break;
		case Anchor_Pos.Lower_Left:
			vector = (topLeft = new Vector3(0f, num4, offsetZ));
			bottomRight = new Vector3(num, 0f, offsetZ);
			break;
		case Anchor_Pos.Lower_Center:
			vector = (topLeft = new Vector3(num * -0.5f, num4, offsetZ));
			bottomRight = new Vector3(num * 0.5f, 0f, offsetZ);
			break;
		case Anchor_Pos.Lower_Right:
			vector = (topLeft = new Vector3(0f - num, num4, offsetZ));
			bottomRight = new Vector3(0f, 0f, offsetZ);
			break;
		}
		switch (alignment)
		{
		case Alignment_Type.Left:
		{
			for (int k = 0; k < lines.Length; k++)
			{
				Layout_Line(vector, lines[k], num2);
				num2 += lines[k].Length + 1;
				ZeroQuad(num2 - 1);
				vector.y -= lineSpaceSize;
			}
			break;
		}
		case Alignment_Type.Center:
		{
			for (int l = 0; l < lines.Length; l++)
			{
				Layout_Line(vector + Vector3.right * 0.5f * (num - array[l]), lines[l], num2);
				num2 += lines[l].Length + 1;
				ZeroQuad(num2 - 1);
				vector.y -= lineSpaceSize;
			}
			break;
		}
		case Alignment_Type.Right:
		{
			for (int j = 0; j < lines.Length; j++)
			{
				Layout_Line(vector + Vector3.right * (num - array[j]), lines[j], num2);
				num2 += lines[j].Length + 1;
				ZeroQuad(num2 - 1);
				vector.y -= lineSpaceSize;
			}
			break;
		}
		}
		if (num2 < capacity)
		{
			for (int m = num2; m < capacity; m++)
			{
				ref Vector3 reference = ref vertices[m * 4];
				reference = Vector3.zero;
				ref Vector3 reference2 = ref vertices[m * 4 + 1];
				reference2 = Vector3.zero;
				ref Vector3 reference3 = ref vertices[m * 4 + 2];
				reference3 = Vector3.zero;
				ref Vector3 reference4 = ref vertices[m * 4 + 3];
				reference4 = Vector3.zero;
			}
		}
	}
}
