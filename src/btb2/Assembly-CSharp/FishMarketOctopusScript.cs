using UnityEngine;

public class FishMarketOctopusScript : MonoBehaviour
{
	public GameObject octopusHead;

	public AudioClip hitSound;

	protected BossScript boss;

	protected GameObject octopus;

	public bool usedLanedMine;

	protected virtual void Start()
	{
		boss = PlayScene.instance.GetBoss();
		if (boss != null)
		{
			Vector3 vector = new Vector3((boss.head.transform.position.x - base.transform.position.x) / 2f, 1f, boss.head.transform.position.z);
			Quaternion identity = Quaternion.identity;
			identity = Quaternion.LookRotation(vector, new Vector3(0f, 0f, 1f));
			identity.x = 0f;
			identity.y = 0f;
			base.gameObject.transform.rotation = identity;
			base.transform.Rotate(0f, 0f, 90f);
			base.rigidbody.AddForce(vector * 4f, ForceMode.VelocityChange);
		}
	}

	protected virtual void OnTriggerEnter(Collider iCollider)
	{
		if (!(iCollider.tag == GHConst.TAG_BODY_PART))
		{
			return;
		}
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		if (!(boss == null) && boss.head.hairGO.GetComponent<tk2dSprite>().color.a != 0f)
		{
			if (octopusHead != null)
			{
				octopus = Object.Instantiate(octopusHead, boss.head.hairGO.transform.position, boss.head.hairGO.transform.rotation) as GameObject;
				usedLanedMine = true;
			}
			octopus.transform.parent = boss.head.transform;
			octopus.transform.localPosition += new Vector3(0f, 0.2f, -0.1f);
			boss.head.hairGO.GetComponent<tk2dSprite>().color = new Color(0f, 0f, 0f, 0f);
			if (hitSound != null)
			{
				GHTool.PlaySound(hitSound);
			}
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective17).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective17);
			}
			boss.AttackBoss(0f, 10f, WoundID.None, WeaponID.None, null);
			Object.Destroy(base.gameObject);
		}
	}
}
