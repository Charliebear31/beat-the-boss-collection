using System.Collections;
using UnityEngine;

public class ArcadeHadokenStageObjectScript : StageObjectScript
{
	public GameObject hadokenPrefab;

	protected bool ready = true;

	protected override void Start()
	{
		base.Start();
		base.collider.enabled = false;
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		ArcadeHadokenInsertCoinScript component = base.transform.parent.gameObject.GetComponent<ArcadeHadokenInsertCoinScript>();
		if (ready && component != null && component.getHadokenLeft() > 0)
		{
			base.ClickAction(iBeganPos, iCurrentPos);
			if (hadokenPrefab != null)
			{
				Object.Instantiate(hadokenPrefab, GHConst.POS_OFF_SCREEN, Quaternion.identity);
			}
			component.useHadoken();
			ready = false;
			StartCoroutine(cooldown(1f));
		}
	}

	protected IEnumerator cooldown(float seconds)
	{
		yield return new WaitForSeconds(seconds);
		ready = true;
	}
}
