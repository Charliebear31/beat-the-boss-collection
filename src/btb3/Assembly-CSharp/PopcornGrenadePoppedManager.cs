using System.Collections;
using UnityEngine;

public class PopcornGrenadePoppedManager : MonoBehaviour
{
	public int popcornAllowed = 50;

	public float butterResetTime = 5f;

	protected GameObject[] popcornObjects;

	protected int currentIndex;

	public int popcornCount;

	public bool buttered;

	public GameObject butterPS;

	public AudioClip butterDispenserSound;

	protected bool destroyReady;

	public GameObject spout;

	public float spoutTime = 2f;

	protected float spoutWidth;

	protected float spoutHeight;

	protected virtual void Start()
	{
		spoutHeight = PlayScene.instance.mainCamera.orthographicSize;
		if (spout != null)
		{
			BoxCollider component = spout.GetComponent<BoxCollider>();
			if (component != null)
			{
				spoutHeight -= component.size.y;
				spoutWidth = component.size.x / 2f;
			}
		}
		popcornObjects = new GameObject[popcornAllowed];
		currentIndex = 0;
		Debug.Log("popcorn popped manager created");
	}

	public virtual void registerPopcorn(GameObject newPopcorn)
	{
		if (popcornObjects[currentIndex] != null)
		{
			Object.Destroy(popcornObjects[currentIndex]);
		}
		if (++popcornCount >= 50 && !buttered)
		{
			AddButter();
		}
		popcornObjects[currentIndex] = newPopcorn;
		currentIndex++;
		currentIndex %= popcornAllowed;
	}

	public virtual void AddButter()
	{
		ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia26, 1);
		Transform bossBodyTransform = PlayScene.instance.GetBossBodyTransform();
		Vector3 iPosition = new Vector3(bossBodyTransform.position.x, spoutHeight, -0.54f);
		if (!(butterPS != null))
		{
			return;
		}
		PlayScene.instance.InstantiateManagedGO(butterPS, iPosition, Quaternion.identity);
		SoundManager.instance.PlaySound(butterDispenserSound, iPosition);
		buttered = true;
		if (spout != null)
		{
			if (bossBodyTransform.position.x >= 0f)
			{
				base.gameObject.transform.position = new Vector3(bossBodyTransform.position.x + spoutWidth, spoutHeight, -0.54f);
				base.gameObject.transform.localScale = new Vector3(1f, 1f, 1f);
			}
			else
			{
				base.gameObject.transform.position = new Vector3(bossBodyTransform.position.x - spoutWidth, spoutHeight, -0.54f);
				base.gameObject.transform.localScale = new Vector3(-1f, 1f, 1f);
			}
			spout.SetActive(value: true);
		}
		StartCoroutine("RemoveSpout");
		StartCoroutine("EndButtered");
	}

	public virtual void DestroyPopcorn()
	{
		if (--popcornCount <= 0 && destroyReady)
		{
			Object.Destroy(base.gameObject);
		}
	}

	public virtual void OnDestroy()
	{
		buttered = false;
	}

	public virtual void DestroyPopppedManager()
	{
		if (popcornCount == 0)
		{
			Object.Destroy(base.gameObject);
		}
		else
		{
			destroyReady = true;
		}
	}

	protected virtual IEnumerator RemoveSpout()
	{
		yield return new WaitForSeconds(spoutTime);
		if (spout != null)
		{
			spout.SetActive(value: false);
		}
	}

	protected virtual IEnumerator EndButtered()
	{
		yield return new WaitForSeconds(butterResetTime);
		buttered = false;
	}
}
