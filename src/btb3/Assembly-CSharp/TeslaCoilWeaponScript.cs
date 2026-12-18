using System;
using System.Collections;
using UnityEngine;

public class TeslaCoilWeaponScript : WeaponScript
{
	public AudioClip idleSound;

	public AudioClip hitSound;

	public GameObject spark;

	public Transform lightningStart;

	public LineRenderer lightningLine;

	public LineRenderer[] branches;

	public float[] hitCoolDown;

	public int totalSkipCounter = 3;

	public int totalShotCounter = 3;

	public int numNodes = 10;

	public float shootDistance = 1.5f;

	public float idleCoolDown = 0.5f;

	public float noice = 0.005f;

	private BossScript boss;

	private int skipCounter;

	private int shotCounter;

	private bool isShooting;

	private Vector3[] nodeLocations;

	public GameObject OverloadPS;

	protected override void Start()
	{
		base.Start();
		base.transform.rotation = Quaternion.identity;
		lightningLine.SetVertexCount(numNodes);
		nodeLocations = new Vector3[numNodes];
		SoundManager.instance.PlaySound(idleSound, base.gameObject, 0.5f);
		SoundManager.endOfSoundClipDelegate = (SoundManager.EndOfSoundClipDelegate)Delegate.Combine(SoundManager.endOfSoundClipDelegate, new SoundManager.EndOfSoundClipDelegate(ElectricIdle));
		boss = PlayScene.instance.GetCurrentBoss();
		shotCounter = 0;
		skipCounter = totalSkipCounter;
		isShooting = false;
		StartCoroutine(CheckToShoot(idleCoolDown));
	}

	protected override void Update()
	{
		base.Update();
		if (!isShooting)
		{
			return;
		}
		if (shotCounter < totalShotCounter)
		{
			if (skipCounter < totalSkipCounter)
			{
				skipCounter++;
				return;
			}
			skipCounter = 0;
			if (!boss)
			{
				boss = PlayScene.instance.GetCurrentBoss();
			}
			Vector3 position = lightningStart.position;
			Vector3 position2 = boss.head.transform.position;
			switch (UnityEngine.Random.Range(1, 6))
			{
			case 1:
				position2 = boss.body.transform.position;
				break;
			case 2:
				position2 = boss.rightFoot.transform.position;
				break;
			case 3:
				position2 = boss.rightHand.transform.position;
				break;
			case 4:
				position2 = boss.leftFoot.transform.position;
				break;
			case 5:
				position2 = boss.leftHand.transform.position;
				break;
			}
			position2.z += 0.01f;
			position.x += UnityEngine.Random.Range(0f - noice, noice);
			position.y += UnityEngine.Random.Range(0f - noice, noice);
			position.z = position2.z;
			nodeLocations[0] = position;
			lightningLine.SetPosition(0, position);
			float x = position.x;
			float x2 = position2.x;
			float y = position.y;
			float y2 = position2.y;
			for (int i = 1; i < numNodes - 1; i++)
			{
				Vector3 zero = Vector3.zero;
				float num = (float)i / ((float)numNodes - 1f);
				zero.x = x + (x2 - x) * num;
				zero.y = y + (y2 - y) * num;
				zero.z = position2.z;
				if (branches.Length > i - 1)
				{
					if (UnityEngine.Random.value > 0.5f)
					{
						branches[i - 1].SetPosition(0, nodeLocations[i - 1]);
						Vector3 position3 = zero;
						position3.x += UnityEngine.Random.Range((0f - noice) * 2f, noice * 2f);
						position3.y += UnityEngine.Random.Range((0f - noice) * 2f, noice * 2f);
						position3.z += 0.01f;
						branches[i - 1].SetPosition(1, position3);
					}
					else
					{
						branches[i - 1].SetPosition(0, position);
						branches[i - 1].SetPosition(1, position);
					}
				}
				zero.x += UnityEngine.Random.Range(0f - noice, noice);
				zero.y += UnityEngine.Random.Range(0f - noice, noice);
				nodeLocations[i] = zero;
				lightningLine.SetPosition(i, zero);
				if (shotCounter == 0)
				{
					CreateSpark(zero);
				}
			}
			Vector3 vector = position2;
			nodeLocations[numNodes - 1] = vector;
			lightningLine.SetPosition(numNodes - 1, vector);
			shotCounter++;
		}
		else
		{
			isShooting = false;
			shotCounter = 0;
			for (int j = 0; j < numNodes; j++)
			{
				Vector3 position4 = lightningStart.position;
				nodeLocations[j] = position4;
				lightningLine.SetPosition(j, position4);
			}
			LineRenderer[] array = branches;
			foreach (LineRenderer lineRenderer in array)
			{
				Vector3 position5 = lightningStart.position;
				lineRenderer.SetPosition(0, position5);
				lineRenderer.SetPosition(1, position5);
			}
		}
	}

	protected override void OnDestroy()
	{
		SoundManager.endOfSoundClipDelegate = (SoundManager.EndOfSoundClipDelegate)Delegate.Remove(SoundManager.endOfSoundClipDelegate, new SoundManager.EndOfSoundClipDelegate(ElectricIdle));
		base.OnDestroy();
	}

	private void ElectricIdle(string iClipName, int iIntanceID)
	{
		if (iIntanceID == base.gameObject.GetInstanceID())
		{
			SoundManager.instance.PlaySound(idleSound, base.gameObject, 0.5f);
		}
	}

	private IEnumerator CheckToShoot(float delay)
	{
		yield return new WaitForSeconds(delay);
		if (!boss)
		{
			boss = PlayScene.instance.GetCurrentBoss();
		}
		if (!boss.IsBossDead() && Vector3.Distance(boss.head.transform.position, base.transform.position) < shootDistance)
		{
			isShooting = true;
			Vector3 position = boss.head.transform.position;
			position.x += UnityEngine.Random.Range(-0.2f, 0.2f);
			position.y += UnityEngine.Random.Range(-0.2f, 0.2f);
			CreateSpark(position);
			BodyPart component = boss.head.gameObject.GetComponent<BodyPart>();
			boss.AttackBoss(damage[base.weaponLevelInInt], coinsPerHit[base.weaponLevelInInt], WoundID.Bruise, weaponID, component);
			float value = UnityEngine.Random.value;
			if (value > 0.5f)
			{
				boss.PlayElectrifiedAction(0.5f);
				if (value > 0.75f)
				{
					SoundManager.instance.PlaySound(hitSound, boss.head.transform.position);
				}
			}
			else
			{
				boss.PlayTwitchingAction();
				if (value < 0.25f)
				{
					boss.PlayJumpAction(iIsLeft: true);
				}
				else
				{
					boss.PlayJumpAction(iIsLeft: false);
				}
			}
			StartCoroutine(CheckToShoot(hitCoolDown[base.weaponLevelInInt]));
		}
		else
		{
			StartCoroutine(CheckToShoot(idleCoolDown));
		}
	}

	private void CreateSpark(Vector3 iPosition)
	{
		if (spark != null)
		{
			GameObject gameObject = null;
			gameObject = UnityEngine.Object.Instantiate(spark, iPosition, base.transform.rotation);
		}
	}

	public void Overload()
	{
		Debug.Log("Objective: overload");
		UnityEngine.Object.Instantiate(OverloadPS, theTransform.position, Quaternion.identity);
		DestroyWeapon();
	}
}
