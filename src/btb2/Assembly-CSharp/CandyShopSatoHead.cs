using UnityEngine;

public class CandyShopSatoHead : MonoBehaviour
{
	public tk2dSprite expressionSprite;

	private BossExpression expression = BossExpression.Happy;

	private void Update()
	{
		base.rigidbody.AddForce(100f * Vector3.up, ForceMode.Force);
		if (base.rigidbody.velocity.sqrMagnitude > 0.6f)
		{
			if (expression != BossExpression.Ehehe)
			{
				expression = BossExpression.Ehehe;
				expressionSprite.SetSprite("Expression_Ehehe_0");
			}
		}
		else if (expression != BossExpression.Happy)
		{
			expression = BossExpression.Happy;
			expressionSprite.SetSprite("Expression_Happy_0");
		}
	}
}
