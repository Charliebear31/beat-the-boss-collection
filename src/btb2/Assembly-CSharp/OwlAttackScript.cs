using System.Collections;
using UnityEngine;

public class OwlAttackScript : StageObjectScript
{
	public double activateTime = 2.0;

	protected double timestamp;

	public GameObject[] Eyes;

	public GameObject sonicBoom;

	public GameObject body;

	public AudioClip owlAttackSound;

	public AudioClip owlLaughAttackSound;

	private bool laughing;

	private new void Start()
	{
		timestamp = Time.time;
	}

	private new void Update()
	{
		if ((double)Time.fixedTime - timestamp > activateTime)
		{
			timestamp = Time.time;
			StartCoroutine(AttackBoss());
		}
	}

	protected void OnTriggerEnter(Collider iCollider)
	{
		if (iCollider.gameObject.GetComponent<FoamFingerWeaponScript>() != null)
		{
			LaughAttackBoss();
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective56).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective56);
			}
		}
	}

	public IEnumerator AttackBoss()
	{
		for (int j = 0; j < Eyes.Length; j++)
		{
			GHTool.ChangeSprite(Eyes[j].gameObject, "OwlSwirls");
		}
		if (!laughing)
		{
			GHTool.PlaySound(owlAttackSound, body.gameObject.transform.position);
		}
		else
		{
			GHTool.PlaySound(owlLaughAttackSound, body.gameObject.transform.position);
		}
		Vector3 bossPosition = PlayScene.instance.GetCurrentBoss().head.transform.position - body.gameObject.transform.position;
		Vector3 pos = body.gameObject.transform.position;
		pos.z = -0.6f;
		GameObject newMissile = Object.Instantiate(sonicBoom) as GameObject;
		newMissile.transform.position = pos;
		newMissile.gameObject.rigidbody.AddForce((bossPosition - newMissile.gameObject.transform.position).normalized * 300f, ForceMode.Acceleration);
		yield return new WaitForSeconds(1.3f);
		for (int i = 0; i < Eyes.Length; i++)
		{
			GHTool.ChangeSprite(Eyes[i].gameObject, "_DefaultNone");
		}
		laughing = false;
	}

	public void LaughAttackBoss()
	{
		if (!laughing)
		{
			laughing = true;
			StartCoroutine(AttackBoss());
		}
	}
}
