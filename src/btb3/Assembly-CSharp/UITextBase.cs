using UnityEngine;

public abstract class UITextBase : MonoBehaviour, IUIText, IUseCamera
{
	protected IControl parentControl;

	public bool persistent;

	public abstract string Text { get; set; }

	public virtual bool Persistent
	{
		get
		{
			return persistent;
		}
		set
		{
			if (value)
			{
				Object.DontDestroyOnLoad(this);
				persistent = value;
			}
		}
	}

	public virtual IControl Parent
	{
		get
		{
			return parentControl;
		}
		set
		{
			parentControl = value;
		}
	}

	public abstract Color Color { get; set; }

	public abstract bool Clipped { get; set; }

	public abstract Rect3D ClippingRect { get; set; }

	public abstract Vector3 TopLeft { get; }

	public abstract Vector3 BottomRight { get; }

	public abstract Vector3 UnclippedTopLeft { get; }

	public abstract Vector3 UnclippedBottomRight { get; }

	public abstract bool IsWidthLimited { get; }

	public abstract float ZOffset { get; set; }

	public abstract float BaseHeight { get; }

	public abstract float LineSpan { get; }

	public abstract bool Password { get; set; }

	public abstract string MaskingCharacter { get; set; }

	public abstract bool Multiline { get; set; }

	public abstract SpriteText.Anchor_Pos Anchor { get; set; }

	public abstract float MaxWidth { get; set; }

	public abstract bool RemoveUnsupportedCharacters { get; set; }

	public abstract bool ParseTags { get; set; }

	public abstract Camera RenderCamera { get; set; }

	public static UITextBase Create(IControl control)
	{
		UITextBase uITextBase = SpriteText.CreateInstance(control);
		uITextBase.Parent = control;
		return uITextBase;
	}

	public abstract void SetColor(Color c);

	public abstract void Unclip();

	public abstract void Hide(bool tf);

	public abstract bool IsHidden();

	public abstract void Copy(IUIText text);

	public abstract Vector3 GetInsertionPointPos(int charIndex);

	public abstract int GetNearestInsertionPoint(Vector3 point);

	public abstract int PlainIndexToDisplayIndex(int plainCharIndex);

	public abstract int DisplayIndexToPlainIndex(int dispCharIndex);

	protected virtual void OnChange()
	{
		if (parentControl == null)
		{
			return;
		}
		if (parentControl is AutoSpriteControlBase)
		{
			if (((AutoSpriteControlBase)parentControl).includeTextInAutoCollider)
			{
				((AutoSpriteControlBase)parentControl).UpdateCollider();
			}
			((AutoSpriteControlBase)parentControl).FindOuterEdges();
		}
		else if (parentControl is ControlBase && ((ControlBase)parentControl).includeTextInAutoCollider)
		{
			((ControlBase)parentControl).UpdateCollider();
		}
	}

	public abstract void UpdateCamera();

	public abstract void SetCamera();

	public abstract void SetCamera(Camera cam);

	public abstract void Start();

	Transform IUIText.get_transform()
	{
		return base.transform;
	}

	GameObject IUIText.get_gameObject()
	{
		return base.gameObject;
	}
}
