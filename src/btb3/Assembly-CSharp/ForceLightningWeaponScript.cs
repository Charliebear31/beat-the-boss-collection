using System;
using System.Collections;
using UnityEngine;

public class ForceLightningWeaponScript : SlashWeaponScript
{
	public float maxDistance = 1f;

	public int numNodes = 5;

	public float noice = 0.005f;

	public float hitCoolDown = 1f;

	private float coolDownCounter;

	private LineRenderer lightningLine;

	private Vector3[] nodeLocations;

	public LineRenderer[] branches;

	private bool isBeingDragged;

	private BossScript boss;

	public GameObject spark;

	public AudioClip lightningHitSound;

	public AudioClip lightningIdleSound;

	private bool isPlayingIdle;

	private AudioSource idleSound;

	public int totalSkipCounter = 3;

	private int skipCounter;

	public int totalSparkCounter = 5;

	private int sparkCounter;

	protected override void Start()
	{
		base.Start();
		boss = PlayScene.instance.GetBoss();
		lightningLine = GetComponent<LineRenderer>();
		lightningLine.SetVertexCount(numNodes);
		nodeLocations = new Vector3[numNodes];
		skipCounter = totalSkipCounter;
		sparkCounter = totalSparkCounter;
		coolDownCounter = hitCoolDown;
		SoundManager.endOfSoundClipDelegate = (SoundManager.EndOfSoundClipDelegate)Delegate.Combine(SoundManager.endOfSoundClipDelegate, new SoundManager.EndOfSoundClipDelegate(ElectricIdle));
		isPlayingIdle = false;
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
		SoundManager.endOfSoundClipDelegate = (SoundManager.EndOfSoundClipDelegate)Delegate.Remove(SoundManager.endOfSoundClipDelegate, new SoundManager.EndOfSoundClipDelegate(ElectricIdle));
	}

	protected override void Update()
	{
		base.Update();
		if (!isBeingDragged)
		{
			return;
		}
		coolDownCounter += Time.deltaTime;
		if (coolDownCounter > hitCoolDown)
		{
			coolDownCounter = 0f;
			if (boss == null)
			{
				boss = PlayScene.instance.GetBoss();
			}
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
					SoundManager.instance.PlaySound(lightningHitSound, boss.head.transform.position);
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
		}
		skipCounter++;
		sparkCounter++;
	}

	public override void DoSlash(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos)
	{
		if (!isBeingDragged)
		{
			isBeingDragged = true;
			if (boss == null)
			{
				boss = PlayScene.instance.GetBoss();
			}
			if (!isPlayingIdle)
			{
				idleSound = SoundManager.instance.PlaySound(lightningIdleSound, base.gameObject, 0.5f);
				isPlayingIdle = true;
			}
		}
		else
		{
			if (skipCounter < totalSkipCounter)
			{
				return;
			}
			skipCounter = 0;
			if (boss == null)
			{
				boss = PlayScene.instance.GetBoss();
			}
			Vector3 vector = iEndedPos;
			Vector3 position = boss.head.transform.position;
			position.z += 0.1f;
			vector.z = position.z;
			nodeLocations[0] = vector;
			lightningLine.SetPosition(0, vector);
			float x = vector.x;
			float x2 = position.x;
			float y = vector.y;
			float y2 = position.y;
			for (int i = 1; i < numNodes - 1; i++)
			{
				Vector3 zero = Vector3.zero;
				float num = (float)i / ((float)numNodes - 1f);
				zero.x = x + (x2 - x) * num;
				zero.y = y + (y2 - y) * num;
				zero.z = position.z;
				if (branches.Length > i - 1)
				{
					if (UnityEngine.Random.value > 0.5f)
					{
						branches[i - 1].SetPosition(0, nodeLocations[i - 1]);
						Vector3 position2 = zero;
						position2.x += UnityEngine.Random.Range((0f - noice) * 2f, noice * 2f);
						position2.y += UnityEngine.Random.Range((0f - noice) * 2f, noice * 2f);
						position2.z += 0.01f;
						branches[i - 1].SetPosition(1, position2);
					}
					else
					{
						branches[i - 1].SetPosition(0, vector);
						branches[i - 1].SetPosition(1, vector);
					}
				}
				zero.x += UnityEngine.Random.Range(0f - noice, noice);
				zero.y += UnityEngine.Random.Range(0f - noice, noice);
				nodeLocations[i] = zero;
				lightningLine.SetPosition(i, zero);
				if (sparkCounter >= totalSparkCounter)
				{
					CreateSpark(zero);
				}
			}
			Vector3 vector2 = position;
			vector2.x += UnityEngine.Random.Range(0f - noice, noice);
			vector2.y += UnityEngine.Random.Range(0f - noice, noice);
			lightningLine.SetPosition(numNodes - 1, vector2);
			nodeLocations[numNodes - 1] = vector2;
			Vector3 b = iEndedPos;
			b.z = ((!weaponInFrontOfBoss) ? (-0.48f) : (-0.54f));
			base.gameObject.transform.position = Vector3.Lerp(base.gameObject.transform.position, b, 0.5f);
			if (sparkCounter >= totalSparkCounter)
			{
				sparkCounter = 0;
			}
		}
	}

	public override void DoneSlash()
	{
		isBeingDragged = false;
		Vector3 position = base.gameObject.transform.position;
		for (int i = 0; i < numNodes; i++)
		{
			nodeLocations[i] = position;
			lightningLine.SetPosition(i, position);
		}
		LineRenderer[] array = branches;
		foreach (LineRenderer lineRenderer in array)
		{
			lineRenderer.SetPosition(0, position);
			lineRenderer.SetPosition(1, position);
		}
		if (!isBeingDragged && idleSound != null)
		{
			idleSound.Stop();
		}
	}

	private void ElectricIdle(string iClipName, int iIntanceID)
	{
		if (iIntanceID == base.gameObject.GetInstanceID())
		{
			if (isBeingDragged)
			{
				SoundManager.instance.PlaySound(lightningIdleSound, base.gameObject, 0.5f);
			}
			else
			{
				StartCoroutine(CoolDown());
			}
		}
	}

	private IEnumerator CoolDown()
	{
		yield return new WaitForSeconds(1f);
		isPlayingIdle = false;
		if (isBeingDragged)
		{
			SoundManager.instance.PlaySound(lightningIdleSound, base.gameObject, 0.5f);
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
}
