namespace LWF;

public class LWFContainer : Button
{
	private LWF m_child;

	public LWF child => m_child;

	public LWFContainer(Movie parent, LWF child)
	{
		m_lwf = parent.lwf;
		m_parent = parent;
		m_child = child;
	}

	public override bool CheckHit(float px, float py)
	{
		Button button = m_child.InputPoint((int)px, (int)py);
		return button != null;
	}

	public override void RollOver()
	{
	}

	public override void RollOut()
	{
		if (m_child.focus != null)
		{
			m_child.focus.RollOut();
			m_child.ClearFocus(m_child.focus);
		}
	}

	public override void Press()
	{
		m_child.InputPress();
	}

	public override void Release()
	{
		m_child.InputRelease();
	}

	public override void KeyPress(int code)
	{
		m_child.InputKeyPress(code);
	}
}
