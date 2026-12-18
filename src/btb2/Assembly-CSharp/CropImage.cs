using UnityEngine;

public class CropImage : MonoBehaviour
{
	public static void Crop(Texture2D texture, int width, int height, int startX, int startY)
	{
		int width2 = texture.width;
		int num = height + startY;
		int num2 = width + startX;
		Color[] pixels = texture.GetPixels();
		Color[] array = new Color[width * height];
		if (num2 > texture.width || num > texture.height)
		{
			MonoBehaviour.print("TRYING TO CROP OUTSIDE OF IMAGE");
			return;
		}
		int num3 = 0;
		for (int i = startY; i < num; i++)
		{
			for (int j = startX; j < num2; j++)
			{
				ref Color reference = ref array[num3];
				reference = pixels[i * width2 + j];
				num3++;
			}
		}
		texture.Resize(width, height);
		texture.SetPixels(array);
		texture.Apply();
	}

	public static void Crop(Texture2D texture, int width, int height)
	{
		Crop(texture, width, height, 0, 0);
	}

	public static void Rotate(Texture2D texture, int rotations)
	{
		rotations %= 4;
		if (rotations == 0)
		{
			return;
		}
		Color[] pixels = texture.GetPixels();
		Color[] array = new Color[texture.width * texture.height];
		int width = texture.width;
		int height = texture.height;
		int num = 0;
		switch (rotations)
		{
		case 1:
		{
			for (int num3 = width - 1; num3 >= 0; num3--)
			{
				for (int j = 0; j < height; j++)
				{
					ref Color reference2 = ref array[num];
					reference2 = pixels[num3 + j * width];
					num++;
				}
			}
			break;
		}
		case 2:
		{
			for (int num4 = height - 1; num4 >= 0; num4--)
			{
				for (int num5 = width - 1; num5 >= 0; num5--)
				{
					ref Color reference3 = ref array[num];
					reference3 = pixels[num4 * width + num5];
					num++;
				}
			}
			break;
		}
		case 3:
		{
			for (int i = 0; i < width; i++)
			{
				for (int num2 = height - 1; num2 >= 0; num2--)
				{
					ref Color reference = ref array[num];
					reference = pixels[i + width * num2];
					num++;
				}
			}
			break;
		}
		}
		texture.SetPixels(array);
		texture.Apply();
	}
}
