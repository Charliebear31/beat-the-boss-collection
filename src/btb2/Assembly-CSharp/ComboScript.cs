using System.Collections;
using UnityEngine;

public class ComboScript : MonoBehaviour
{
	protected int showCounter;

	private Vector3 COUNT_FRONT = new Vector3(0f, 0f, -0.01f);

	private Vector3 COUNT_BACK = new Vector3(0f, 0f, 0f);

	private Vector3 SCREEN_POSITION = new Vector3(0.74f, -0.5f, -2.5f);

	protected int comboCount;

	public int maxCombo = 100;

	public Transform LvlUpLocation;

	public GameObject LvlUpPs;

	private int LEVEL_ONE = 100;

	private int LEVEL_TWO = 110;

	private int LEVEL_THREE = 120;

	private int LEVEL_FOUR = 130;

	public GameObject[] hitCounters;

	protected SpriteText[] comboSpriteCount;

	public GameObject BarBack;

	public GameObject BarBar;

	public GameObject BarBorder;

	public Transform barBottomTran;

	private Vector3 barTop;

	private Vector3 barBottom;

	protected void Start()
	{
		FontModel fontModel = GameModel.instance.fontModel;
		comboSpriteCount = new SpriteText[hitCounters.Length];
		for (int i = 0; i < hitCounters.Length; i++)
		{
			comboSpriteCount[i] = hitCounters[i].GetComponent<SpriteText>();
			comboSpriteCount[i].Text = " ";
		}
		COUNT_FRONT.x = hitCounters[0].transform.localPosition.x;
		COUNT_FRONT.y = hitCounters[0].transform.localPosition.y;
		COUNT_BACK.x = hitCounters[0].transform.localPosition.x;
		COUNT_BACK.y = hitCounters[0].transform.localPosition.y;
		base.transform.parent = PlayScene.instance.mainCamera.transform;
		base.transform.localPosition = SCREEN_POSITION;
		barTop = BarBar.transform.localPosition;
		barBottom = barBottomTran.localPosition;
		HideText();
		for (int j = 0; j < hitCounters.Length; j++)
		{
			Vector3 localPosition = hitCounters[j].transform.localPosition;
			localPosition.y += 0.6f;
			hitCounters[j].transform.localPosition = localPosition;
		}
	}

	protected void Update()
	{
		for (int i = 0; i < hitCounters.Length; i++)
		{
			if (hitCounters[i].transform.localPosition.z == 0f)
			{
				Color color = comboSpriteCount[i].Color;
				color.a -= 0.05f;
				comboSpriteCount[i].Color = color;
			}
			if (hitCounters[i].transform.localScale.x > 1f)
			{
				Vector3 localScale = hitCounters[i].transform.localScale;
				localScale.x -= 0.1f;
				localScale.y -= 0.1f;
				localScale.z -= 0.1f;
				hitCounters[i].transform.localScale = localScale;
			}
		}
	}

	public void ResetAll()
	{
		HideText();
		base.transform.localScale = Vector3.one;
		base.transform.localPosition = SCREEN_POSITION;
	}

	public void ShowText()
	{
		DisplayCombo(0);
		ShowBar();
	}

	public void HideText()
	{
		for (int i = 0; i < comboSpriteCount.Length; i++)
		{
			Color color = comboSpriteCount[i].Color;
			color.a = 0f;
			comboSpriteCount[i].Color = color;
		}
		HideBar();
	}

	public void ShowBar()
	{
		Color color = BarBack.GetComponent<tk2dSprite>().color;
		color.a = 1f;
		BarBack.GetComponent<tk2dSprite>().color = color;
		color = BarBar.GetComponent<tk2dSprite>().color;
		color.a = 1f;
		BarBar.GetComponent<tk2dSprite>().color = color;
		color = BarBorder.GetComponent<tk2dSprite>().color;
		color.a = 1f;
		BarBorder.GetComponent<tk2dSprite>().color = color;
	}

	public void HideBar()
	{
		Color color = BarBack.GetComponent<tk2dSprite>().color;
		color.a = 0f;
		BarBack.GetComponent<tk2dSprite>().color = color;
		color = BarBar.GetComponent<tk2dSprite>().color;
		color.a = 0f;
		BarBar.GetComponent<tk2dSprite>().color = color;
		color = BarBorder.GetComponent<tk2dSprite>().color;
		color.a = 0f;
		BarBorder.GetComponent<tk2dSprite>().color = color;
	}

	public void DisplayCombo(int count)
	{
		comboCount = count;
		showCounter = (showCounter + 1) % 3;
		for (int i = 0; i < comboSpriteCount.Length; i++)
		{
			comboSpriteCount[i].gameObject.transform.localPosition = COUNT_BACK;
		}
		Vector3 eulerAngles = base.transform.rotation.eulerAngles;
		eulerAngles.z = Random.Range(-20, 20);
		GHTool.RotateTo(hitCounters[showCounter], eulerAngles, 0f);
		hitCounters[showCounter].transform.localScale = Vector3.one * 1.5f;
		hitCounters[showCounter].transform.localPosition = COUNT_FRONT;
		comboSpriteCount[showCounter].Text = count.ToString();
		Color color = comboSpriteCount[showCounter].Color;
		color.g = 1f - (float)count / 100f;
		color.a = 1f;
		comboSpriteCount[showCounter].Color = color;
		PlayScene.instance.mainCameraScript.SetBorderAlpha((float)count * 2f / 100f);
		Vector3 localScale = BarBar.transform.localScale;
		localScale.y = 1f - (float)(maxCombo - count) / (float)maxCombo;
		if (localScale.y > 1f)
		{
			localScale.y = 1f;
		}
		BarBar.transform.localScale = localScale;
		Vector3 localPosition = barBottom;
		localPosition.y = (barTop.y - barBottom.y) * localScale.y + barBottom.y;
		if (localPosition.y > barTop.y)
		{
			localPosition.y = barTop.y;
		}
		BarBar.transform.localPosition = localPosition;
		if (count == LEVEL_ONE || count == LEVEL_TWO || count == LEVEL_THREE || count == LEVEL_FOUR)
		{
			PlayScene.instance.InstantiateManagedGO(LvlUpPs, LvlUpLocation.position, Quaternion.identity);
		}
	}

	public void ShowFinalScore()
	{
		HideBar();
		for (int i = 0; i < hitCounters.Length; i++)
		{
			Vector3 localPosition = hitCounters[i].transform.localPosition;
			localPosition.y -= 0.6f;
			hitCounters[i].transform.localPosition = localPosition;
		}
		Vector3 position = PlayScene.instance.mainCameraScript.transform.position;
		position.z = base.transform.position.z;
		GHTool.MoveTo(base.gameObject, position, 1f);
		GHTool.ScaleTo(base.gameObject, Vector3.one * 2f, 3f);
		StartCoroutine(HideAfter(3f));
	}

	public int GetComboCount()
	{
		return comboCount;
	}

	protected IEnumerator HideAfter(float time)
	{
		yield return new WaitForSeconds(time);
		ResetAll();
	}
}
