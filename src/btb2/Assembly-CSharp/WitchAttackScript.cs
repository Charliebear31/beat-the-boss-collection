using System.Collections;
using UnityEngine;

public class WitchAttackScript : StageObjectScript
{
	public double activateTime = 2.0;

	protected double timestamp;

	public AudioClip WitchAttackSound;

	public GameObject[] throwables;

	public GameObject[] droppables;

	public GameObject throwPS;

	public GameObject weaponsResetHolder;

	private bool shotDown;

	protected override void Start()
	{
		timestamp = Time.time;
	}

	protected override void Update()
	{
		if ((double)Time.fixedTime - timestamp > activateTime)
		{
			timestamp = Time.time;
			StartCoroutine(AttackBoss());
		}
	}

	public IEnumerator AttackBoss()
	{
		iTween.MoveTo(base.gameObject, iTween.Hash("path", iTweenPath.GetPath("WitchFlyPath"), "time", 2.3f, "easetype", iTween.EaseType.linear));
		shotDown = false;
		yield return new WaitForSeconds(1.3f);
		if (Random.Range(1, 100) < 70)
		{
			GHTool.PlaySound(WitchAttackSound, base.gameObject.transform.position);
			Vector3 bossPosition = PlayScene.instance.GetCurrentBoss().head.transform.position - base.transform.position;
			Quaternion rotation = Quaternion.LookRotation(bossPosition, new Vector3(0f, 0f, -1f));
			rotation.x = 0f;
			rotation.y = 0f;
			Vector3 aimVector = base.transform.position + rotation * Vector3.up - base.transform.position;
			Vector3 pos2 = base.gameObject.transform.position;
			pos2.z = -0.5f;
			GameObject newMissile2 = Object.Instantiate(throwables[Random.Range(0, throwables.Length)]) as GameObject;
			newMissile2.gameObject.transform.parent = weaponsResetHolder.gameObject.transform;
			newMissile2.transform.rotation = rotation;
			GameObject throwablePS = Object.Instantiate(throwPS) as GameObject;
			throwablePS.transform.position = newMissile2.transform.position;
			throwablePS.transform.parent = newMissile2.transform;
			newMissile2.GetComponent<WeaponScript>().InitWeaponScript(pos2, 1);
			newMissile2.gameObject.rigidbody.AddForce((bossPosition - newMissile2.gameObject.transform.position).normalized * 500f, ForceMode.Acceleration);
		}
		else
		{
			Vector3 pos = base.gameObject.transform.position;
			pos.z = -0.5f;
			GameObject newMissile = Object.Instantiate(droppables[Random.Range(0, droppables.Length)]) as GameObject;
			newMissile.gameObject.transform.parent = weaponsResetHolder.gameObject.transform;
			AutoDestroyObject auto1 = newMissile.AddComponent<AutoDestroyObject>();
			auto1.destroyTime = 60f;
			GameObject throwablePS2 = Object.Instantiate(throwPS) as GameObject;
			throwablePS2.transform.position = newMissile.transform.position;
			throwablePS2.transform.parent = newMissile.transform;
			newMissile.GetComponent<WeaponScript>().InitWeaponScript(pos, 1);
		}
	}

	public void OnTriggerEnter(Collider iCollider)
	{
		if (shotDown || !(iCollider.gameObject.GetComponent<GunWeaponScript>() != null))
		{
			return;
		}
		shotDown = true;
		Vector3[] path = iTweenPath.GetPath("WitchFlyPath");
		Vector3[] array = new Vector3[path.Length];
		for (int i = 0; i < array.Length; i++)
		{
			if (i == 0)
			{
				ref Vector3 reference = ref array[0];
				reference = base.transform.position;
			}
			else
			{
				Vector3 vector = new Vector3(-1.5f * (float)i, -1f * (float)i, 0f);
				ref Vector3 reference2 = ref array[i];
				reference2 = array[0] + vector;
			}
			iTweenPath.paths["witchflypath"].nodes[i] = array[i];
		}
		iTween.Stop();
		iTween.MoveTo(base.gameObject, iTween.Hash("path", iTweenPath.GetPath("WitchFlyPath"), "time", 2f, "easetype", iTween.EaseType.linear));
		GHTool.RotateBy(iPosition: new Vector3(0f, 0f, 180f), iGameObject: base.gameObject, iDuration: 1f);
		for (int j = 0; j < path.Length; j++)
		{
			iTweenPath.paths["witchflypath"].nodes[j] = path[j];
		}
		StartCoroutine(ResetWitch());
		if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective65).objectiveState == ObjectiveState.Showing)
		{
			GameModel.instance.CompleteObjective(ObjectiveID.Objective65);
		}
	}

	public IEnumerator ResetWitch()
	{
		yield return new WaitForSeconds(2f);
		iTween.Stop();
		Vector3 home = new Vector3(3f, 3f, 1.357913f);
		base.transform.position = home;
		base.transform.rotation = Quaternion.identity;
	}
}
