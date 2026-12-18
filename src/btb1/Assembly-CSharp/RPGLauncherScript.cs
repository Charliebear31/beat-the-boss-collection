using System.Collections;
using UnityEngine;

public class RPGLauncherScript : LauncherScript
{
	public ParticleSystem RPGBackPS;

	protected GameObject RPGBack;

	protected override void Start()
	{
		base.Start();
		Transform transform = base.gameObject.transform.FindChild("RPGBack");
		if (transform != null)
		{
			RPGBack = transform.gameObject;
		}
	}

	protected override void Update()
	{
		base.Update();
	}

	public override void FireLauncherAction()
	{
		CockRPG();
	}

	private void CockRPG()
	{
		StartCoroutine(CockRPGHelper());
	}

	private IEnumerator CockRPGHelper()
	{
		if (RPGBack == null)
		{
			Debug.LogWarning("RPGBack is null");
			Transform tempGO = base.gameObject.transform.FindChild("RPGBack");
			if (tempGO != null)
			{
				RPGBack = tempGO.gameObject;
			}
		}
		if (RPGBack != null)
		{
			Vector3 pos = RPGBack.transform.localPosition;
			Vector3 RPG_BACK_POS = new Vector3(pos.x, pos.y, pos.z);
			GHUtility.MoveTo(iPosition: RPG_BACK_POS - new Vector3(0f, 0.1f, 0f), iGameObject: RPGBack, iDuration: 0.02f);
			yield return new WaitForSeconds(0.01f);
			GHUtility.MoveTo(RPGBack, RPG_BACK_POS, 0.02f);
		}
		GameObject smokeGO = GameController.instance.InstantiatePS(RPGBackPS.gameObject, Vector3.zero, Quaternion.identity);
		if (smokeGO != null)
		{
			smokeGO.transform.parent = base.gameObject.transform;
			smokeGO.transform.localPosition = new Vector3(0.012f, 1.3f, 0f);
			smokeGO.transform.localScale = new Vector3(1f, 1f, 1f);
			Quaternion rotation = Quaternion.LookRotation(new Vector3(-90f, 0f, 0f), new Vector3(0f, 0f, -1f));
			rotation.y = 0f;
			rotation.z = 0f;
			smokeGO.transform.localRotation = rotation;
			ParticleSystem smokePS = smokeGO.GetComponent<ParticleSystem>();
			smokePS.Play();
		}
	}
}
