using System.Collections;
using UnityEngine;

public class ArcadeMoleHammerScript : MonoBehaviour
{
	public GameObject collisionBossPS;

	public GameObject collisionMolePS;

	public AudioClip collisionBossSound;

	public AudioClip collisionMoleSound;

	public GameObject mole;

	protected bool collidedWithBoss;

	protected Vector3 orgPos;

	private void Start()
	{
		base.transform.parent = PlayScene.instance.GetCurrentStage().transform;
		orgPos = base.transform.position;
		base.transform.position = new Vector3(base.transform.position.x, 1f, base.transform.position.z);
		StartCoroutine(slamHammer());
	}

	protected virtual void OnTriggerEnter(Collider iCollider)
	{
		if (!collidedWithBoss && iCollider.tag == GHConst.TAG_BODY_PART)
		{
			float num = 1 - Random.Range(0, 2) * 2;
			PlayScene.instance.GetBossBodyTransform().rigidbody.AddForce(new Vector3(5f * (0f - num), 10f, 0f), ForceMode.VelocityChange);
			collidedWithBoss = true;
			if (collisionBossPS != null)
			{
				PlayScene.instance.InstantiateManagedGO(collisionBossPS, iCollider.transform.position, Quaternion.identity);
			}
			if (collisionBossSound != null)
			{
				GHTool.PlaySound(collisionBossSound, base.transform.position);
			}
			PlayScene.instance.GetBoss().AttackBoss(10f, 3f, WoundID.Bruise, WeaponID.None, iCollider.GetComponent<BodyPart>());
		}
		else if (iCollider.gameObject.name.Contains(mole.name))
		{
			if (PlayScene.instance.GetCurrentStage().gameObject.GetComponent<ArcadeStageScript>() != null)
			{
				PlayScene.instance.GetCurrentStage().gameObject.GetComponent<ArcadeStageScript>().arcadeUpdateScore(1);
			}
			iCollider.gameObject.GetComponent<ArcadeMoleStageObjectScript>().setHit();
		}
	}

	private IEnumerator slamHammer()
	{
		GHTool.MoveTo(base.gameObject, orgPos + new Vector3(0f, 0.3f, 0f), 0.13f);
		yield return new WaitForSeconds(0.13f);
		if (collisionMolePS != null)
		{
			PlayScene.instance.InstantiateManagedGO(collisionMolePS, base.transform.position + new Vector3(0f, -0.4f, -0.2f), Quaternion.identity);
		}
		if (collisionMoleSound != null)
		{
			GHTool.PlaySound(collisionMoleSound, base.transform.position);
		}
		PlayScene.instance.mainCameraScript.shakeCamera(0.3f, 0.03f);
		GHTool.ScaleTo(base.gameObject, new Vector3(1.2f, 0.8f, 1f), 0.15f);
		yield return new WaitForSeconds(0.15f);
		GHTool.ScaleTo(base.gameObject, new Vector3(1f, 1f, 1f), 0.1f);
		yield return new WaitForSeconds(0.1f);
		GHTool.MoveTo(base.gameObject, orgPos + new Vector3(0f, 3f, 0f), 0.1f);
		yield return new WaitForSeconds(0.5f);
		Object.Destroy(base.gameObject);
	}
}
