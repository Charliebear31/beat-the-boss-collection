namespace LWF.UnityRenderer;

public class CacheItem<Type>
{
	private Type m_entity;

	private int m_refCount;

	public CacheItem(Type entity)
	{
		m_entity = entity;
		m_refCount = 0;
	}

	public int Ref()
	{
		return ++m_refCount;
	}

	public int Unref()
	{
		return --m_refCount;
	}

	public int RefCount()
	{
		return m_refCount;
	}

	public Type Entity()
	{
		return m_entity;
	}
}
