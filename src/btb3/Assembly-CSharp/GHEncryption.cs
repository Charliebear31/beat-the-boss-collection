using System.Text;
using UnityEngine;

public class GHEncryption : MonoBehaviour
{
	private static int[] encryptionKey = new int[9] { 7, 3, 2, 5, 4, 2, 5, 5, 3 };

	public static string SimpleEncrypt(string iInput)
	{
		char[] array = iInput.ToCharArray();
		int num = encryptionKey.Length;
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < array.Length; i++)
		{
			stringBuilder.Append((char)(array[i] + encryptionKey[i % num]));
		}
		return stringBuilder.ToString();
	}

	public static string SimpleDecrypt(string iInput)
	{
		char[] array = iInput.ToCharArray();
		int num = encryptionKey.Length;
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < array.Length; i++)
		{
			stringBuilder.Append((char)(array[i] - encryptionKey[i % num]));
		}
		return stringBuilder.ToString();
	}
}
