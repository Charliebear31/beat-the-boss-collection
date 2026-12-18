using System;
using System.Collections;
using UnityEngine;

public class KeyboardModel : MonoBehaviour
{
	private static KeyboardModel sharedInstance;

	private TouchScreenKeyboard keyboard;

	private InputField currentInputField;

	private bool isKeyboardShowing;

	private string currentString = string.Empty;

	public static KeyboardModel instance => sharedInstance;

	private void Awake()
	{
		sharedInstance = this;
	}

	private void Start()
	{
	}

	private void Update()
	{
	}

	public void RegisterInputField(InputField iInputField)
	{
		iInputField.inputFieldOnFocusDelegate = (InputField.InputFieldOnFocusDelegate)Delegate.Combine(iInputField.inputFieldOnFocusDelegate, new InputField.InputFieldOnFocusDelegate(InputFieldOnFocusHandler));
	}

	public void UnRegisterInputField(InputField iInputField)
	{
		iInputField.inputFieldOnFocusDelegate = (InputField.InputFieldOnFocusDelegate)Delegate.Remove(iInputField.inputFieldOnFocusDelegate, new InputField.InputFieldOnFocusDelegate(InputFieldOnFocusHandler));
		InputFieldOnUnfocusHandler(iInputField, iWasCanceled: true);
		if (currentInputField == iInputField)
		{
			currentInputField = null;
		}
	}

	public void UnFocusCurrentInputField(bool iWasCanceled)
	{
		if (currentInputField != null)
		{
			InputFieldOnUnfocusHandler(currentInputField, iWasCanceled);
		}
	}

	public void ClearText()
	{
		currentString = string.Empty;
	}

	private void InputFieldOnFocusHandler(InputField iInputField)
	{
		if (currentInputField != null)
		{
			InputFieldOnUnfocusHandler(currentInputField, iWasCanceled: true);
		}
		currentInputField = iInputField;
		isKeyboardShowing = true;
		currentString = iInputField.GetCurrentText();
		keyboard = TouchScreenKeyboard.Open(currentString, TouchScreenKeyboardType.Default, iInputField.autoCorrectSpelling, multiline: false, iInputField.isPassword, alert: false, string.Empty);
		StartCoroutine(CheckKeyboardInput());
	}

	private void InputFieldEnterPressedHandler(InputField iInputField)
	{
		if (iInputField.enterCountsAsDoneAndClose)
		{
			InputFieldOnUnfocusHandler(currentInputField, iWasCanceled: false);
		}
		else
		{
			iInputField.EnterPressed();
		}
	}

	private void InputFieldOnUnfocusHandler(InputField iInputField, bool iWasCanceled)
	{
		if (currentInputField != null)
		{
			currentInputField.SetUnfocus(iWasCanceled);
		}
		isKeyboardShowing = false;
		currentInputField = null;
	}

	private IEnumerator CheckKeyboardInput()
	{
		while (!keyboard.done && !keyboard.wasCanceled)
		{
			if (currentInputField != null)
			{
				currentInputField.SetText(keyboard.text);
			}
			yield return new WaitForSeconds(0.1f);
		}
		if (currentInputField != null)
		{
			InputFieldOnUnfocusHandler(currentInputField, keyboard.wasCanceled);
		}
		yield return new WaitForSeconds(0f);
	}
}
