using UnityEngine;

public class MessageCreateDiamonds : Message
{
	public float diamondAmount;

	public Vector3 position;

	public Transform fromTransform;

	public bool isDiamond;

	public MessageCreateDiamonds(float _diamondAmount, Transform _transform)
	{
		new MessageCreateDiamonds(_diamondAmount, new Vector3(0f, 0f, -0.54f), _transform);
	}

	public MessageCreateDiamonds(float _diamondAmount)
	{
		new MessageCreateDiamonds(_diamondAmount, new Vector3(0f, 0f, -0.54f), null);
	}

	public MessageCreateDiamonds(float _diamondAmount, Vector3 _position)
	{
		new MessageCreateDiamonds(_diamondAmount, _position, null);
	}

	public MessageCreateDiamonds(float _diamondAmount, Vector3 _position, Transform _transform)
	{
		diamondAmount = _diamondAmount;
		position = _position;
		fromTransform = _transform;
		register("MSG_CREATE_DIAMONDS");
	}
}
