using UnityEngine;

public class PlayerInteractionZone : MonoBehaviour
{
	public GameObject collidee;

	private void OnTriggerEnter(Collider other)
	{
		if(other.gameObject.tag == "Interactable Item")
		{
			collidee = other.gameObject;
		}
	}

	private void OnTriggerExit(Collider other)
	{
		if (other.gameObject.tag == "Interactable Item")
		{
			collidee = null;
		}
	}
}
