using System.Collections;
using UnityEngine;

public class FastFoodDisplayCaseDetonaterScript : DetonatableObjectScript
{
	public FastFoodDisplayCaseScript caseScript;

	protected override IEnumerator DetonateWithDelayIEnum()
	{
		yield return new WaitForSeconds(detonateDelay);
		caseScript.DetonateAction();
	}
}
