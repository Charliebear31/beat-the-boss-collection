using System.Collections;
using UnityEngine;

public class BoxingGloveWeaponScript : WeaponScript
{
	protected bool isSlashing;

	public Vector2 dragOffset = new Vector2(0f, 0f);

	public float dragTime = 1f;

	private float dragTimer;

	public float range = 1f;

	public GameObject boxingGloveBulletPrefab;

	public GameObject boxingGloveSuperBulletPrefab;

	public float[] punchCoolDownTime = new float[3] { 0.5f, 0.4f, 0.3f };

	private float punchCoolDownTimer;

	private ArrayList comboTracker;

	public float comboResetTime = 1.5f;

	private float comboResetTimer;

	private bool[] level0Combo0 = new bool[5] { true, false, true, false, true };

	private bool[] level0Combo1 = new bool[5] { false, true, false, true, false };

	private bool[] level1Combo0 = new bool[4] { true, true, false, false };

	private bool[] level1Combo1 = new bool[4] { false, false, true, true };

	private bool[] level2Combo0 = new bool[4] { true, true, true, true };

	private bool[] level2Combo1 = new bool[4];

	protected override void Start()
	{
		base.Start();
		comboTracker = new ArrayList();
	}

	protected override void Update()
	{
		base.Update();
		dragTimer += Time.deltaTime;
		punchCoolDownTimer -= Time.deltaTime;
		comboResetTimer -= Time.deltaTime;
		if (comboResetTimer <= 0f)
		{
			comboTracker.Clear();
		}
	}

	public override void InitialLaunch(Vector3 aimPosition, float force)
	{
	}

	public virtual void WeaponAction(Vector3 iTouchEndedPosition, TouchType iTouchType)
	{
		switch (iTouchType)
		{
		case TouchType.OnBegan:
			dragTimer = 0f;
			isSlashing = true;
			break;
		case TouchType.OnMoved:
		case TouchType.OnStationary:
		{
			Vector3 worldPos = GameController.instance.ghTool.GetWorldPos(iTouchEndedPosition);
			worldPos.x += dragOffset.x;
			worldPos.y += dragOffset.y;
			worldPos.z = -0.54f;
			base.gameObject.transform.position = Vector3.Lerp(base.gameObject.transform.position, worldPos, 0.5f);
			break;
		}
		case TouchType.OnEnded:
			if (dragTimer <= dragTime && punchCoolDownTimer <= 0f)
			{
				doPunch();
				punchCoolDownTimer = punchCoolDownTime[currentLevel];
			}
			isSlashing = false;
			break;
		}
	}

	private void doPunch()
	{
		bool flag = false;
		Collider[] array = Physics.OverlapSphere(base.transform.position, range);
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			if (collider.gameObject.tag == "BodyPart" && collider.gameObject.name == "head")
			{
				flag = true;
				break;
			}
		}
		if (!flag || !(boxingGloveBulletPrefab != null))
		{
			return;
		}
		Vector3 vector = ((!(bossHead != null)) ? Vector3.zero : bossHead.transform.position);
		bool flag2 = vector.x < base.transform.position.x;
		Vector3 position = vector;
		position += ((!flag2) ? Vector3.left : Vector3.right) + ((!flag2) ? Vector3.left : Vector3.right) * Random.value * 2.5f;
		position += Vector3.down * Random.value * 3f;
		if (checkForCombo())
		{
			MonoBehaviour.print("Did combo!");
			if (boxingGloveSuperBulletPrefab != null)
			{
				if ((double)Random.value < 0.3)
				{
					position = vector + Vector3.down * 4f;
				}
				else
				{
					position = vector + ((!flag2) ? Vector3.left : Vector3.right) * 2.5f;
					position.y = (Random.value - 0.5f) * 6f;
				}
				GameObject gameObject = Object.Instantiate(boxingGloveSuperBulletPrefab, position, Quaternion.identity) as GameObject;
				gameObject.GetComponent<WeaponScript>().InitialLaunch(vector, gameObject.GetComponent<WeaponScript>().initialForce * 5f);
				gameObject.GetComponent<WeaponScript>().currentLevel = currentLevel;
				if (flag2)
				{
					Vector3 localScale = gameObject.transform.localScale;
					localScale.x *= -1f;
					gameObject.transform.localScale = localScale;
				}
			}
			comboTracker.Clear();
		}
		else
		{
			GameObject gameObject2 = Object.Instantiate(boxingGloveBulletPrefab, position, Quaternion.identity) as GameObject;
			gameObject2.GetComponent<WeaponScript>().InitialLaunch(vector, gameObject2.GetComponent<WeaponScript>().initialForce);
			gameObject2.GetComponent<WeaponScript>().currentLevel = currentLevel;
			if (flag2)
			{
				Vector3 one = Vector3.one;
				one.x = -1f;
				gameObject2.transform.localScale = one;
			}
			comboTracker.Insert(0, flag2);
			comboResetTimer = comboResetTime;
		}
	}

	private bool checkForCombo()
	{
		if (comboTracker.Count < 4)
		{
			return false;
		}
		bool flag = comboTracker.Count >= level0Combo0.Length;
		bool flag2 = comboTracker.Count >= level0Combo1.Length;
		bool flag3 = comboTracker.Count >= level1Combo0.Length && currentLevel > 0;
		bool flag4 = comboTracker.Count >= level1Combo1.Length && currentLevel > 0;
		bool flag5 = comboTracker.Count >= level2Combo0.Length && currentLevel > 1;
		bool flag6 = comboTracker.Count >= level2Combo1.Length && currentLevel > 1;
		if (flag)
		{
			for (int i = 0; i < level0Combo0.Length; i++)
			{
				if (!flag)
				{
					break;
				}
				if ((bool)comboTracker[i] != level0Combo0[i])
				{
					flag = false;
				}
			}
		}
		if (flag2)
		{
			for (int j = 0; j < level0Combo1.Length; j++)
			{
				if (!flag2)
				{
					break;
				}
				if ((bool)comboTracker[j] != level0Combo1[j])
				{
					flag2 = false;
				}
			}
		}
		if (flag3)
		{
			for (int k = 0; k < level1Combo0.Length; k++)
			{
				if (!flag3)
				{
					break;
				}
				if ((bool)comboTracker[k] != level1Combo0[k])
				{
					flag3 = false;
				}
			}
		}
		if (flag4)
		{
			for (int l = 0; l < level1Combo1.Length; l++)
			{
				if (!flag4)
				{
					break;
				}
				if ((bool)comboTracker[l] != level1Combo1[l])
				{
					flag4 = false;
				}
			}
		}
		if (flag5)
		{
			for (int m = 0; m < level2Combo0.Length; m++)
			{
				if (!flag5)
				{
					break;
				}
				if ((bool)comboTracker[m] != level2Combo0[m])
				{
					flag5 = false;
				}
			}
		}
		if (flag6)
		{
			for (int n = 0; n < level2Combo1.Length; n++)
			{
				if (!flag6)
				{
					break;
				}
				if ((bool)comboTracker[n] != level2Combo1[n])
				{
					flag6 = false;
				}
			}
		}
		return flag || flag2 || flag3 || flag4 || flag5 || flag6;
	}

	public override void DragEndedOnMenuButton()
	{
		isSlashing = false;
	}
}
