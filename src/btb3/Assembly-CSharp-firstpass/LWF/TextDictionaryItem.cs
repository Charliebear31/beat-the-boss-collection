namespace LWF;

public class TextDictionaryItem
{
	public string text;

	public TextRenderer renderer;

	public TextDictionaryItem(string t)
	{
		text = t;
	}

	public TextDictionaryItem(string t, TextRenderer r)
	{
		text = t;
		renderer = r;
	}
}
