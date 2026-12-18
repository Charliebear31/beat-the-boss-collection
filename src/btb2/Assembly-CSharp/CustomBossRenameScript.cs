using System.Collections;
using UnityEngine;

public class CustomBossRenameScript : CustomBossButtonScript
{
	public string defaultName = "Name your boss!";

	public SpriteText currentName;

	private bool alreadyClicked;

	private TouchScreenKeyboard keyboard;

	private void Start()
	{
		if (currentName != null)
		{
			currentName.Text = GameModel.instance.playerInfo.customBossName;
			if (currentName.Text == string.Empty)
			{
				currentName.Text = defaultName;
			}
		}
	}

	public override void TouchAction(GameObject iTouchedGO, int index, Vector3 iBeganPos, Vector3 iCurrentPos, TouchType iTouchType)
	{
		if (!alreadyClicked)
		{
			alreadyClicked = true;
			keyboard = TouchScreenKeyboard.Open(GameModel.instance.playerInfo.customBossName, TouchScreenKeyboardType.NamePhonePad, autocorrection: false, multiline: false, secure: false, alert: false, "Name your boss!");
			if (keyboard != null)
			{
				StartCoroutine(CheckInput());
			}
		}
	}

	protected IEnumerator CheckInput()
	{
		while (!keyboard.done && !keyboard.wasCanceled)
		{
			yield return new WaitForSeconds(0.1f);
		}
		alreadyClicked = false;
		string name = keyboard.text;
		if (name.Length > 24)
		{
			name = name.Substring(0, 24);
		}
		GameModel.instance.playerInfo.SetCustomBossName(name);
		if (currentName != null)
		{
			currentName.Text = name;
			if (currentName.Text == string.Empty)
			{
				currentName.Text = defaultName;
			}
		}
		yield return null;
	}
}
