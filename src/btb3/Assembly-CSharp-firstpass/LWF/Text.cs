using LWF.Format;

namespace LWF;

public class Text : Object
{
	protected string m_name;

	public string name => m_name;

	public Text(LWF lwf, Movie p, int objId, int instId = -1)
		: base(lwf, p, global::LWF.Format.Object.Type.TEXT, objId)
	{
		global::LWF.Format.Text text = lwf.data.texts[objId];
		m_dataMatrixId = text.matrixId;
		if (text.nameStringId != -1)
		{
			m_name = lwf.data.strings[text.nameStringId];
		}
		else if (instId >= 0 && instId < lwf.data.instanceNames.Length)
		{
			int instanceNameStringId = lwf.GetInstanceNameStringId(instId);
			if (instanceNameStringId != -1)
			{
				m_name = lwf.data.strings[instanceNameStringId];
			}
		}
		TextRenderer textRenderer = lwf.rendererFactory.ConstructText(lwf, objId, this);
		string text2 = null;
		if (text.stringId != -1)
		{
			text2 = lwf.data.strings[text.stringId];
		}
		if (text.nameStringId == -1 && string.IsNullOrEmpty(name))
		{
			if (text.stringId != -1)
			{
				textRenderer.SetText(text2);
			}
		}
		else
		{
			lwf.SetTextRenderer(p.GetFullName(), name, text2, textRenderer);
		}
		m_renderer = textRenderer;
	}
}
