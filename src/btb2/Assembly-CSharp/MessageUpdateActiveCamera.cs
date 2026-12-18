public class MessageUpdateActiveCamera : Message
{
	public ActiveCamera activeCamera { get; private set; }

	public MessageUpdateActiveCamera(ActiveCamera iActiveCamera)
	{
		activeCamera = iActiveCamera;
		register("MSG_UPDATE_ACTIVE_CAMERA");
	}
}
