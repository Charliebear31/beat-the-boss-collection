using UnityEngine;

public interface IUIText : IUseCamera
{
	string Text { get; set; }

	bool Persistent { get; set; }

	IControl Parent { get; set; }

	Color Color { get; set; }

	bool Clipped { get; set; }

	Rect3D ClippingRect { get; set; }

	Vector3 TopLeft { get; }

	Vector3 BottomRight { get; }

	Vector3 UnclippedTopLeft { get; }

	Vector3 UnclippedBottomRight { get; }

	bool IsWidthLimited { get; }

	float ZOffset { get; set; }

	float BaseHeight { get; }

	float LineSpan { get; }

	bool Password { get; set; }

	string MaskingCharacter { get; set; }

	bool Multiline { get; set; }

	SpriteText.Anchor_Pos Anchor { get; set; }

	float MaxWidth { get; set; }

	bool RemoveUnsupportedCharacters { get; set; }

	bool ParseTags { get; set; }

	Transform transform { get; }

	GameObject gameObject { get; }

	void SetColor(Color c);

	void Unclip();

	void Hide(bool tf);

	bool IsHidden();

	void Copy(IUIText text);

	Vector3 GetInsertionPointPos(int charIndex);

	int GetNearestInsertionPoint(Vector3 point);

	int PlainIndexToDisplayIndex(int plainCharIndex);

	int DisplayIndexToPlainIndex(int dispCharIndex);
}
