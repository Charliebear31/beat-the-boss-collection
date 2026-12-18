using System.Collections;
using UnityEngine;

public class NailGunLauncherScript : LauncherScript
{
	public float[] KNOB_START_POS = new float[3];

	public float[] KNOB_END_POS = new float[3];

	protected GameObject NailGunKnob;

	protected float[] KNOB_MOVE_POS = new float[3] { 0.1f, 0.1f, 0f };

	protected override void Start()
	{
		base.Start();
		GHUtility.MoveTo(iPosition: new Vector3(KNOB_START_POS[0], KNOB_START_POS[1], 0f), iGameObject: NailGunKnob, iDuration: -0.02f);
		Transform transform = base.gameObject.transform.FindChild("NailGunKnob");
		if (transform != null)
		{
			NailGunKnob = transform.gameObject;
		}
		int num = AMMO[base.CurrentLevel];
		KNOB_MOVE_POS[0] = (KNOB_END_POS[0] - NailGunKnob.transform.localPosition.x) / (float)num;
		KNOB_MOVE_POS[1] = (KNOB_END_POS[1] - NailGunKnob.transform.localPosition.y) / (float)num;
	}

	protected override void Update()
	{
		base.Update();
	}

	public override void FireLauncherAction()
	{
		CockNailGun();
	}

	private void CockNailGun()
	{
		StartCoroutine(CockNailGunHelper());
	}

	private IEnumerator CockNailGunHelper()
	{
		if (NailGunKnob == null)
		{
			Debug.LogWarning("RPGBack or PS is null");
			Transform tempGO = base.gameObject.transform.FindChild("NailGunKnob");
			if (tempGO != null)
			{
				NailGunKnob = tempGO.gameObject;
			}
		}
		if (NailGunKnob != null)
		{
			Vector3 MOVE_AMOUNT = NailGunKnob.transform.localPosition + new Vector3(KNOB_MOVE_POS[0], KNOB_MOVE_POS[1], 0f);
			float duration2 = 0.05f;
			GHUtility.MoveTo(NailGunKnob, MOVE_AMOUNT, duration2);
			yield return new WaitForSeconds(duration2);
		}
		if (ammoRemain <= 2)
		{
			float duration = AMMO_RELOAD_TIME[base.CurrentLevel];
			yield return new WaitForSeconds(duration);
			GHUtility.MoveTo(iPosition: new Vector3(KNOB_START_POS[0], KNOB_START_POS[1], -0.2f), iGameObject: NailGunKnob, iDuration: 0.1f);
		}
	}
}
