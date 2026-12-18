using LWF.Format;

namespace LWF;

public class Button : IObject
{
	private global::LWF.Format.Button m_data;

	private Button m_buttonLink;

	private ButtonEventHandlers m_handler;

	private Matrix m_invert;

	private float m_hitX;

	private float m_hitY;

	public global::LWF.Format.Button data => m_data;

	public float width => (m_data == null) ? 0f : ((float)m_data.width);

	public float height => (m_data == null) ? 0f : ((float)m_data.height);

	public float hitX => m_hitX;

	public float hitY => m_hitY;

	public virtual Button buttonLink
	{
		get
		{
			return m_buttonLink;
		}
		set
		{
			m_buttonLink = value;
		}
	}

	public Button()
	{
	}

	public Button(LWF lwf, Movie parent, int objId, int instId, int matrixId = -1, int colorTransformId = -1)
		: base(lwf, parent, global::LWF.Format.Object.Type.BUTTON, objId, instId)
	{
		m_matrixId = matrixId;
		m_colorTransformId = colorTransformId;
		m_invert = new Matrix();
		m_hitX = -2.1474836E+09f;
		m_hitY = -2.1474836E+09f;
		if (objId >= 0)
		{
			m_data = lwf.data.buttons[objId];
			m_dataMatrixId = m_data.matrixId;
		}
		m_handler = lwf.GetButtonEventHandlers(this);
		if (m_handler != null)
		{
			m_handler.Call(ButtonEventHandlers.Type.LOAD, this);
		}
	}

	public void SetHandlers(ButtonEventHandlers handler)
	{
		if (m_handler != null)
		{
			m_handler.Add(handler);
		}
		else
		{
			m_handler = handler;
		}
	}

	public override void Exec(int matrixId = 0, int colorTransformId = 0)
	{
		base.Exec(matrixId, colorTransformId);
		EnterFrame();
	}

	public override void Update(Matrix m, ColorTransform c)
	{
		base.Update(m, c);
		if (m_handler != null)
		{
			m_handler.Call(ButtonEventHandlers.Type.UPDATE, this);
		}
	}

	public override void Render(bool v, int rOffset)
	{
		if (v && m_handler != null)
		{
			m_handler.Call(ButtonEventHandlers.Type.RENDER, this);
		}
	}

	public override void Destroy()
	{
		m_lwf.ClearFocus(this);
		m_lwf.ClearPressed(this);
		if (m_handler != null)
		{
			m_handler.Call(ButtonEventHandlers.Type.UNLOAD, this);
		}
		base.Destroy();
	}

	public override void LinkButton()
	{
		m_buttonLink = m_lwf.buttonHead;
		m_lwf.buttonHead = this;
	}

	public virtual bool CheckHit(float px, float py)
	{
		Utility.InvertMatrix(m_invert, m_matrix);
		Utility.CalcMatrixToPoint(out var dx, out var dy, px, py, m_invert);
		if (dx >= 0f && dx < (float)m_data.width && dy >= 0f && dy < (float)m_data.height)
		{
			m_hitX = dx;
			m_hitY = dy;
			return true;
		}
		m_hitX = -2.1474836E+09f;
		m_hitY = -2.1474836E+09f;
		return false;
	}

	public void EnterFrame()
	{
		if (m_handler != null)
		{
			m_handler.Call(ButtonEventHandlers.Type.ENTERFRAME, this);
		}
	}

	public virtual void RollOver()
	{
		if (m_handler != null)
		{
			m_handler.Call(ButtonEventHandlers.Type.ROLLOVER, this);
		}
		PlayAnimation(ButtonCondition.Condition.ROLLOVER);
	}

	public virtual void RollOut()
	{
		if (m_handler != null)
		{
			m_handler.Call(ButtonEventHandlers.Type.ROLLOUT, this);
		}
		PlayAnimation(ButtonCondition.Condition.ROLLOUT);
	}

	public virtual void Press()
	{
		if (m_handler != null)
		{
			m_handler.Call(ButtonEventHandlers.Type.PRESS, this);
		}
		PlayAnimation(ButtonCondition.Condition.PRESS);
	}

	public virtual void Release()
	{
		if (m_handler != null)
		{
			m_handler.Call(ButtonEventHandlers.Type.RELEASE, this);
		}
		PlayAnimation(ButtonCondition.Condition.RELEASE);
	}

	public virtual void KeyPress(int code)
	{
		if (m_handler != null)
		{
			m_handler.CallKEYPRESS(this, code);
		}
		PlayAnimation(ButtonCondition.Condition.KEYPRESS, code);
	}

	public void PlayAnimation(ButtonCondition.Condition condition, int code = 0)
	{
		ButtonCondition[] buttonConditions = m_lwf.data.buttonConditions;
		for (int i = 0; i < m_data.conditions; i++)
		{
			ButtonCondition buttonCondition = buttonConditions[m_data.conditionId + i];
			if (((uint)buttonCondition.condition & (uint)condition) != 0 && (condition != ButtonCondition.Condition.KEYPRESS || buttonCondition.keyCode == code))
			{
				m_lwf.PlayAnimation(buttonCondition.animationId, m_parent, this);
			}
		}
	}
}
