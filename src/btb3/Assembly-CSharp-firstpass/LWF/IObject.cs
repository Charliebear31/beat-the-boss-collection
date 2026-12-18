using LWF.Format;

namespace LWF;

public class IObject : Object
{
	protected int m_instanceId;

	protected int m_iObjectId;

	protected string m_name;

	protected IObject m_prevInstance;

	protected IObject m_nextInstance;

	protected IObject m_linkInstance;

	protected bool m_alive;

	public IObject nextInstance => m_nextInstance;

	public IObject linkInstance
	{
		get
		{
			return m_linkInstance;
		}
		set
		{
			m_linkInstance = value;
		}
	}

	public int instanceId => m_instanceId;

	public int iObjectId => m_iObjectId;

	public string name => m_name;

	public IObject()
	{
	}

	public IObject(LWF lwf, Movie parent, int type, int objId, int instId)
		: this(lwf, parent, (global::LWF.Format.Object.Type)type, objId, instId)
	{
	}

	public IObject(LWF lwf, Movie parent, global::LWF.Format.Object.Type type, int objId, int instId)
		: base(lwf, parent, type, objId)
	{
		m_alive = true;
		m_prevInstance = null;
		m_nextInstance = null;
		m_linkInstance = null;
		m_instanceId = ((instId < lwf.data.instanceNames.Length) ? instId : (-1));
		m_iObjectId = lwf.GetIObjectOffset();
		if (m_instanceId >= 0)
		{
			int instanceNameStringId = lwf.GetInstanceNameStringId(m_instanceId);
			m_name = ((instanceNameStringId != -1) ? lwf.data.strings[instanceNameStringId] : null);
			IObject instance = m_lwf.GetInstance(m_instanceId);
			if (instance != null)
			{
				instance.m_prevInstance = this;
			}
			m_nextInstance = instance;
			m_lwf.SetInstance(m_instanceId, this);
		}
	}

	public override void Destroy()
	{
		if (m_type != global::LWF.Format.Object.Type.ATTACHEDMOVIE && m_instanceId >= 0)
		{
			IObject instance = m_lwf.GetInstance(m_instanceId);
			if (instance == this)
			{
				m_lwf.SetInstance(m_instanceId, m_nextInstance);
			}
			if (m_nextInstance != null)
			{
				m_nextInstance.m_prevInstance = m_prevInstance;
			}
			if (m_prevInstance != null)
			{
				m_prevInstance.m_nextInstance = m_nextInstance;
			}
		}
		base.Destroy();
		m_alive = false;
	}

	public virtual void LinkButton()
	{
	}

	public string GetFullName()
	{
		string text = string.Empty;
		string text2 = string.Empty;
		for (IObject @object = this; @object != null; @object = @object.parent)
		{
			if (@object.name == null)
			{
				return null;
			}
			text = @object.name + text2 + text;
			text2 = ".";
		}
		return text;
	}
}
