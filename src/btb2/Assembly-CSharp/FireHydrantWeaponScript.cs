using System.Collections;
using UnityEngine;

public class FireHydrantWeaponScript : WeaponScript
{
	public GameObject[] PSList;

	public GameObject HydrantCap;

	public GameObject FireHydrantTriggerBox;

	public AudioClip WaterSplash;

	private bool firstCollision = true;

	private bool balancingOnHead;

	private bool stillGood = true;

	protected override void Start()
	{
		base.Start();
		for (int i = 0; i < PSList.Length; i++)
		{
			PSList[i].GetComponent<ParticleEmitter>().emit = false;
		}
		FireHydrantTriggerBox.GetComponent<WeaponScript>().InitWeaponScript(FireHydrantTriggerBox.transform.position, base.weaponLevelInInt);
		StartCoroutine(HydrantPop());
	}

	private IEnumerator HydrantPop()
	{
		yield return new WaitForSeconds(2f);
		for (int i = 0; i < PSList.Length; i++)
		{
			PSList[i].GetComponent<ParticleEmitter>().emit = true;
		}
		HydrantCap.transform.parent = null;
		HydrantCap.GetComponent<Rigidbody>().isKinematic = false;
		HydrantCap.GetComponent<Rigidbody>().useGravity = true;
		HydrantCap.rigidbody.AddForce(new Vector3(Random.Range(-1, 1), 5f, 0f) * 100f, ForceMode.Acceleration);
		GHTool.PlaySound(WaterSplash);
		GetComponent<AudioRepeatScript>().StartLoop();
		FireHydrantTriggerBox.GetComponent<FireHydrantTriggerBoxWeaponScript>().activateTriggerStay = true;
		FireHydrantTriggerBox.GetComponent<FireHydrantTriggerBoxWeaponScript>().canAttack = true;
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		base.OnCollisionEnter(iCollision);
		if (firstCollision)
		{
			firstCollision = false;
			if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
			{
				MonoBehaviour.print("Landed On the Head");
				balancingOnHead = true;
				StartCoroutine(BalacningOnHead());
			}
		}
		if (balancingOnHead && iCollision.gameObject.tag != GHConst.TAG_BODY_PART && iCollision.gameObject.name != "HydrantCap")
		{
			MonoBehaviour.print("Hit " + iCollision.gameObject.name);
			stillGood = false;
		}
	}

	private IEnumerator BalacningOnHead()
	{
		yield return new WaitForSeconds(5f);
		balancingOnHead = false;
		if (stillGood)
		{
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective59).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective59);
			}
		}
		else
		{
			MonoBehaviour.print("Not Good");
		}
	}
}
