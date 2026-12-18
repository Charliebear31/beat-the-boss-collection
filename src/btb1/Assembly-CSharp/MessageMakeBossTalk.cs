public class MessageMakeBossTalk : Message
{
	public int bossID = -1;

	public bool hasExpression;

	public float expressionDur = -1f;

	public BossText bossText { get; private set; }

	public BossSound bossSound { get; private set; }

	public BossExpression bossExpression { get; private set; }

	public MessageMakeBossTalk(BossText iBossText, BossSound iBossSound, BossExpression iBossExpression, float iExpressionDur)
	{
		bossText = iBossText;
		bossSound = iBossSound;
		hasExpression = true;
		bossExpression = iBossExpression;
		expressionDur = iExpressionDur;
		register("MSG_ATTACK_BOSS");
	}

	public MessageMakeBossTalk(BossText iBossText, BossSound iBossSound, BossExpression iBossExpression)
	{
		bossText = iBossText;
		bossSound = iBossSound;
		hasExpression = true;
		bossExpression = iBossExpression;
		if (iBossSound.Equals(BossSound.None))
		{
			expressionDur = GHConst.BUBBLE_FADE_TIME;
		}
		register("MSG_ATTACK_BOSS");
	}

	public MessageMakeBossTalk(BossText iBossText, BossSound iBossSound)
	{
		bossText = iBossText;
		bossSound = iBossSound;
		register("MSG_ATTACK_BOSS");
	}
}
