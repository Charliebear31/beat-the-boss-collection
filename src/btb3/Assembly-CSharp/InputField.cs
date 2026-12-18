using System.Collections;
using UnityEngine;

public class InputField : MonoBehaviour
{
	public delegate void InputFieldOnFocusDelegate(InputField iInputField);

	public delegate void InputFieldOnDoneDelegate(bool iWasCanceled);

	public delegate void EnterPressedDelegate();

	public tk2dButton fieldButton;

	public BoxCollider buttonCollider;

	public GHSpriteText fieldText;

	public GHSpriteText defaultText;

	public tk2dSprite cursorSprite;

	public bool isPassword;

	public bool clearInputTextOnClick = true;

	public bool needToMovePanelToTop = true;

	public Transform parentPanelTransform;

	public int maxCharacterLength;

	public float touchableHeightBiggerAmount;

	public bool enterCountsAsDoneAndClose = true;

	public bool autoCorrectSpelling;

	public InputFieldOnFocusDelegate inputFieldOnFocusDelegate;

	public InputFieldOnDoneDelegate inputFieldOnDoneDelegate;

	public EnterPressedDelegate enterPressedDelegate;

	public Vector2 CURSOR_OFFSET = Vector2.zero;

	private bool isOnFocus;

	public bool hasClickedOnce { get; private set; }

	private void Start()
	{
		KeyboardModel.instance.RegisterInputField(this);
		fieldButton.viewCamera = HUD.instance.hudCamera;
		fieldButton.ButtonPressedEvent += FieldButtonPressedHandler;
		hasClickedOnce = false;
		CURSOR_OFFSET.x += fieldText.characterSize * 0.1f;
		SetUnfocus(iWasCanceled: true);
	}

	private void Update()
	{
	}

	private void OnDestroy()
	{
		KeyboardModel.instance.UnRegisterInputField(this);
	}

	private void FieldButtonPressedHandler(tk2dButton iButton)
	{
		SetFocus();
	}

	public void SetText(string iText)
	{
		if (maxCharacterLength > 0 && iText.Length > maxCharacterLength)
		{
			fieldText.Text = iText.Substring(0, maxCharacterLength);
		}
		else
		{
			fieldText.Text = iText;
		}
		UpdateCursorPosition();
	}

	public string GetCurrentText()
	{
		return fieldText.Text;
	}

	public void ClearText()
	{
		MonoBehaviour.print("clear text!!");
		fieldText.Text = string.Empty;
		KeyboardModel.instance.ClearText();
	}

	public void EnterPressed()
	{
		if (enterPressedDelegate != null)
		{
			enterPressedDelegate();
		}
	}

	public void SetUnfocus(bool iWasCanceled)
	{
		isOnFocus = false;
		cursorSprite.gameObject.SetActive(value: false);
		if (inputFieldOnDoneDelegate != null)
		{
			inputFieldOnDoneDelegate(iWasCanceled);
		}
	}

	public void SetFocus()
	{
		if (!isOnFocus)
		{
			if (defaultText != null)
			{
				defaultText.gameObject.SetActive(value: false);
			}
			isOnFocus = true;
			hasClickedOnce = true;
			if (clearInputTextOnClick)
			{
				fieldText.Text = string.Empty;
			}
			cursorSprite.gameObject.SetActive(value: true);
			StartCoroutine(StartBlinkingCursor());
			if (inputFieldOnFocusDelegate != null)
			{
				inputFieldOnFocusDelegate(this);
			}
		}
	}

	private void SetScreenTopY()
	{
	}

	private IEnumerator StartBlinkingCursor()
	{
		Color originalColor = cursorSprite.color;
		float showDuration = 1f;
		float hideDuration = 0.6f;
		while (isOnFocus)
		{
			if (base.gameObject == null)
			{
				Debug.LogError("game object is null!!! destroying");
				isOnFocus = false;
			}
			yield return new WaitForSeconds(showDuration);
			cursorSprite.color = new Color(0f, 0f, 0f, 0f);
			yield return new WaitForSeconds(hideDuration);
			cursorSprite.color = originalColor;
		}
	}

	private void UpdateCursorPosition()
	{
		if (isOnFocus)
		{
			Vector3 localPosition = fieldText.transform.localPosition;
			if (fieldText.Text == string.Empty)
			{
				localPosition.y -= fieldText.CursorHeight;
			}
			else
			{
				localPosition.x += fieldText.CursorWidth;
				localPosition.y -= fieldText.CursorHeight;
			}
			localPosition.x += CURSOR_OFFSET.x;
			localPosition.y += CURSOR_OFFSET.y;
			cursorSprite.transform.localPosition = localPosition;
		}
	}
}
