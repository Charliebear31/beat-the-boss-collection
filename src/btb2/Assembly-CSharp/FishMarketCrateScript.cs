using System.Collections;
using UnityEngine;

public class FishMarketCrateScript : StageObjectScript
{
	public GameObject openState;

	public GameObject closedState;

	public GameObject spawnObject;

	public AudioClip crateSound;

	protected bool isOpen;

	private bool canSpawn = true;

	protected override void Start()
	{
		base.Start();
		if (GameModel.screenRatio == ScreenRatio.iPad)
		{
			base.transform.localPosition = new Vector3(-1.63f, -0.56f, 0f);
		}
		else if (PlayScene.instance.mainCamera.aspect <= 1.7777778f)
		{
			base.transform.localPosition = new Vector3(0.15f - PlayScene.instance.mainCamera.aspect, -0.56f, 0f);
		}
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		base.ClickAction(iBeganPos, iCurrentPos);
		if (!(closedState != null) || !(openState != null))
		{
			return;
		}
		if (!isOpen)
		{
			openState.GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 1f);
			closedState.GetComponent<tk2dSprite>().color = new Color(0f, 0f, 0f, 0f);
			if (canSpawn && Random.value < 0.2f)
			{
				GameObject gameObject = null;
				int num = 1;
				for (int i = 0; i < num; i++)
				{
					if (spawnObject != null)
					{
						gameObject = Object.Instantiate(spawnObject, new Vector3(base.transform.position.x, base.transform.position.y, -0.51f), Quaternion.identity) as GameObject;
					}
					if (gameObject != null)
					{
						gameObject.transform.parent = PlayScene.instance.GetCurrentStage().transform;
						gameObject.rigidbody.AddForce(new Vector3(0f, Random.Range(1f, 3f), 0f), ForceMode.VelocityChange);
						gameObject.rigidbody.AddForce((PlayScene.instance.GetBossHeadTransform().position - base.transform.position) * Random.Range(0.5f, 1f), ForceMode.VelocityChange);
					}
				}
				canSpawn = false;
				StartCoroutine(startCoolDown(20f));
			}
			isOpen = true;
			if (crateSound != null)
			{
				GHTool.PlaySound(crateSound, base.transform.position);
			}
		}
		else
		{
			openState.GetComponent<tk2dSprite>().color = new Color(0f, 0f, 0f, 0f);
			closedState.GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 1f);
			isOpen = false;
			if (crateSound != null)
			{
				GHTool.PlaySound(crateSound, base.transform.position);
			}
		}
	}

	private IEnumerator startCoolDown(float time)
	{
		yield return new WaitForSeconds(time);
		canSpawn = true;
	}
}
