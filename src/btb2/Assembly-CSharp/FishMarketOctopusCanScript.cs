using System.Collections;
using UnityEngine;

public class FishMarketOctopusCanScript : StageObjectScript
{
	public GameObject openedCan;

	public GameObject openedCanBG;

	public GameObject closedCan;

	public GameObject octopus;

	public GameObject tentacle;

	public float cooldown = 15f;

	public AudioClip canOpenSound;

	public AudioClip explosionSound;

	public AudioClip beepSound;

	protected FishMarketStageScript stage;

	protected bool opened;

	protected bool octOut;

	protected bool landIn;

	protected BossScript boss;

	protected override void Start()
	{
		base.Start();
		stage = GameObject.Find("StageFishMarket").GetComponent<FishMarketStageScript>();
		boss = PlayScene.instance.GetBoss();
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		base.ClickAction(iBeganPos, iCurrentPos);
		if (!opened && openedCan != null && openedCanBG != null && closedCan != null && tentacle != null)
		{
			closedCan.GetComponent<tk2dSprite>().color = new Color(0f, 0f, 0f, 0f);
			openedCan.GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 1f);
			openedCanBG.GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 1f);
			opened = true;
			if (canOpenSound != null)
			{
				GHTool.PlaySound(canOpenSound, base.transform.position);
			}
			StopCoroutine("moveTentacle");
			StartCoroutine("moveTentacle");
		}
	}

	protected override void ApplyStageObjectAction(GameObject iTouchedStageObject)
	{
		base.ApplyStageObjectAction(iTouchedStageObject);
		if (!(iTouchedStageObject != null) || !(iTouchedStageObject.tag == GHConst.TAG_BODY_PART))
		{
			return;
		}
		Transform bossHeadTransform = PlayScene.instance.GetBossHeadTransform();
		if (!(bossHeadTransform != null))
		{
			return;
		}
		Transform transform = bossHeadTransform.Find("hairGO");
		if (!(transform != null) || transform.GetComponent<tk2dSprite>().color.a == 0f)
		{
			return;
		}
		if (tentacle != null)
		{
			tentacle.GetComponent<tk2dSprite>().color = new Color(0f, 0f, 0f, 0f);
		}
		if (octopus != null)
		{
			Object.Instantiate(octopus, new Vector3(base.transform.position.x, base.transform.position.y, -0.5f), Quaternion.identity);
			if (landIn)
			{
				stage.SetAddFlames();
			}
		}
	}

	private IEnumerator moveTentacle()
	{
		Vector3 orgPos = tentacle.transform.localPosition;
		while (opened)
		{
			yield return new WaitForSeconds(cooldown);
			if (!opened)
			{
				break;
			}
			Transform bossHeadTransform = PlayScene.instance.GetBossHeadTransform();
			if (!(bossHeadTransform != null))
			{
				continue;
			}
			Transform hairGO = bossHeadTransform.Find("hairGO");
			if (tentacle != null && hairGO != null && hairGO.GetComponent<tk2dSprite>().color.a != 0f)
			{
				tentacle.GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 1f);
				canApplyStageObject = true;
				octOut = true;
				GHTool.MoveTo(tentacle, orgPos + new Vector3(0.05f, 0.25f, 0f), 2f);
				GHTool.RotateBy(tentacle, new Vector3(0f, 0f, -10f), 2f);
				yield return new WaitForSeconds(2f);
				if (landIn && octOut)
				{
					StartCoroutine(LaunchFlamingOcto());
				}
				GHTool.MoveTo(tentacle, orgPos + new Vector3(-0.05f, 0.25f, 0f), 1f);
				GHTool.RotateBy(tentacle, new Vector3(0f, 0f, 40f), 1f);
				yield return new WaitForSeconds(1f);
				GHTool.MoveTo(tentacle, orgPos, 2f);
				GHTool.RotateBy(tentacle, new Vector3(0f, 0f, -30f), 2f);
				yield return new WaitForSeconds(2f);
				octOut = false;
				canApplyStageObject = false;
			}
		}
		yield return null;
	}

	protected void OnTriggerEnter(Collider other)
	{
		if ((bool)other.gameObject.GetComponent<WeaponScript>() && other.gameObject.GetComponent<WeaponScript>().weaponID == WeaponID.Landmine && opened && other.transform.position.y > base.transform.position.y)
		{
			landIn = true;
			Vector3 position = other.gameObject.transform.position;
			position.z = base.transform.position.z + 0.01f;
			other.gameObject.transform.position = position;
			GHTool.MoveTo(other.gameObject, base.transform.position, 0.2f);
			GHTool.ScaleTo(other.gameObject, Vector3.zero, 0.1f);
			StartCoroutine(DestroyAfterScale(other.gameObject));
			GHTool.PlaySound(canOpenSound, base.transform.position);
			if (octOut)
			{
				octOut = false;
				StartCoroutine(LaunchFlamingOcto());
			}
		}
	}

	protected IEnumerator DestroyAfterScale(GameObject other)
	{
		yield return new WaitForSeconds(0.2f);
		if ((bool)other.gameObject && (bool)other.gameObject.GetComponent<WeaponScript>())
		{
			other.gameObject.GetComponent<WeaponScript>().DestroyWeapon();
		}
	}

	protected IEnumerator LaunchFlamingOcto()
	{
		GHTool.PlaySound(beepSound, base.transform.position);
		yield return new WaitForSeconds(1f);
		GHTool.PlaySound(explosionSound, base.transform.position);
		ApplyStageObjectAction(PlayScene.instance.GetBossHeadTransform().gameObject);
		landIn = false;
		if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective53).objectiveState == ObjectiveState.Showing)
		{
			GameModel.instance.CompleteObjective(ObjectiveID.Objective53);
		}
	}
}
