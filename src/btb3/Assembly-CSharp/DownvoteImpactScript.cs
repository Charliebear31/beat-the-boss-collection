using UnityEngine;

public class DownvoteImpactScript : MonoBehaviour
{
	public AudioClip[] tomatoSplat;

	public GameObject tomatoRemain;

	protected virtual void OnParticleCollision(GameObject collidedObject)
	{
		if (!(collidedObject.tag == GHConst.TAG_BODY_PART) || !(Random.value < 0.4f))
		{
			return;
		}
		SoundManager.instance.PlaySound(tomatoSplat, collidedObject.transform.position);
		if (!(tomatoRemain != null))
		{
			return;
		}
		float num = 0.1f;
		SphereCollider component = collidedObject.GetComponent<SphereCollider>();
		if (component != null)
		{
			num = component.radius;
		}
		else
		{
			CapsuleCollider component2 = collidedObject.GetComponent<CapsuleCollider>();
			if (component2 != null)
			{
				num = component2.radius;
			}
		}
		Vector3 vector = Random.insideUnitCircle * num;
		vector.z = -0.01f;
		Quaternion quaternion = Quaternion.LookRotation(vector);
		GameObject gameObject = PlayScene.instance.InstantiateManagedGO(tomatoRemain, vector, Quaternion.identity);
		if (gameObject != null)
		{
			gameObject.transform.parent = collidedObject.transform;
			gameObject.transform.localPosition = vector;
		}
	}
}
