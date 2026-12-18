using System.Collections;
using UnityEngine;

public class TubeManWeaponScript : WeaponScript
{
	public GameObject leftArm;

	public GameObject rightArm;

	private Rigidbody leftRB;

	private Rigidbody rightRB;

	public AudioClip destroySound;

	public float armFlingDelay = 0.2f;

	public Vector3 armFlingPower = new Vector3(0f, 1f, 0f);

	public float armUpwardsForce = 30f;

	private bool attackTowardsBoss;

	public float armAttackDelay = 5f;

	public float armAttackTime = 2f;

	private BossScript boss;

	protected new void Start()
	{
		base.Start();
		base.transform.rotation = Quaternion.identity;
		if (leftArm != null)
		{
			leftRB = leftArm.GetComponent<Rigidbody>();
		}
		if (rightArm != null)
		{
			rightRB = rightArm.GetComponent<Rigidbody>();
		}
		boss = PlayScene.instance.GetBoss();
		StartCoroutine(FlingArmsRandom());
		StartCoroutine(WaitAndAttackTowardsBoss());
	}

	protected new void Update()
	{
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		if (boss == null)
		{
			return;
		}
		if (!attackTowardsBoss)
		{
			Vector3 force = new Vector3(0f, armUpwardsForce * Random.value, 0f);
			if (leftRB != null)
			{
				leftRB.AddForce(force);
			}
			if (rightRB != null)
			{
				rightRB.AddForce(force);
			}
			return;
		}
		Vector3 force2 = PlayScene.instance.GetBoss().headTransform.position - base.gameObject.transform.position;
		force2.Normalize();
		force2 *= armUpwardsForce;
		if (leftRB != null)
		{
			leftRB.AddForce(force2);
		}
		if (rightRB != null)
		{
			rightRB.AddForce(force2);
		}
	}

	private IEnumerator FlingArmsRandom()
	{
		while (true)
		{
			yield return new WaitForSeconds(armFlingDelay);
			if (leftRB != null)
			{
				leftRB.AddForce(armFlingPower * ((!(Random.value > 0.5f)) ? (-1f) : 1f));
			}
			if (rightRB != null)
			{
				rightRB.AddForce(armFlingPower * ((!(Random.value > 0.5f)) ? (-1f) : 1f));
			}
		}
	}

	private IEnumerator WaitAndAttackTowardsBoss()
	{
		while (true)
		{
			yield return new WaitForSeconds(armAttackDelay);
			Debug.Log("Attacking boss!");
			attackTowardsBoss = true;
			yield return new WaitForSeconds(armAttackTime);
			Debug.Log("Done attacking boss!");
			attackTowardsBoss = false;
		}
	}
}
