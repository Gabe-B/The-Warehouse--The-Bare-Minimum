using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class ItemInteraction : MonoBehaviour
{
    public PlayerInput pi;

    public PlayerInteractionZone piz;
    public LayerMask mask;
    public float interactCheckDistance = 10.0f;

    public bool isAtMaxCarryCapacity = false;
    int maxCarryAmount = 5;
    int currentCarryAmount = 0;

    public Transform ItemHeldPosition;
    public Transform InteractCheckPosition;
    public Transform playerCameraPivot;
    public List<CarryableItem> HeldItems;

    public float maxThrowCharge;
    public float throwForce;

    ShelfSlot s_targetShelfSlot;
    CarryableItem c_targetCarryableItem;
    RaycastHit hit;
    float t_throwHeldDuration;
    bool b_hasStartedThrow = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        pi = gameObject.GetComponent<PlayerInput>();
        Mathf.Clamp(t_throwHeldDuration, 0, maxThrowCharge);
    }

    // Update is called once per frame
    void Update()
    {
        //bool isLookingAtInteractable;// = Physics.BoxCast(InteractCheckPosition.position, new Vector3(6, 10, 2), InteractCheckPosition.forward, out hit, Quaternion.identity, interactCheckDistance, mask);

        bool isLookingAtInteractable = piz.collidee ? true : false;

        if (isLookingAtInteractable)
		{
            if (piz.collidee.GetComponent<ShelfSlot>()/*hit.collider.gameObject.GetComponent<ShelfSlot>()*/)
            {
                s_targetShelfSlot = piz.collidee.GetComponent<ShelfSlot>();
                s_targetShelfSlot.GetComponent<Renderer>().material.color = Color.yellow;

                if (pi.actions.FindAction("Interact").WasPressedThisFrame() && !isAtMaxCarryCapacity && s_targetShelfSlot.currentlyOccupied)
                {
                    HeldItems.Add(TryPickupItem(s_targetShelfSlot.TryPickupItemFromShelf(s_targetShelfSlot.Item)));

                    currentCarryAmount++;

                    if (currentCarryAmount == maxCarryAmount)
                    {
                        isAtMaxCarryCapacity = true;
                        currentCarryAmount = maxCarryAmount;
                        Debug.Log("At max carry capacity");
                    }

                    piz.collidee = null;
                }
                else if (pi.actions.FindAction("Interact").WasPressedThisFrame() && !s_targetShelfSlot.currentlyOccupied)
                {
                    CarryableItem i = HeldItems[HeldItems.Count - 1];

                    HeldItems.Remove(i);

                    i.gameObject.GetComponent<Rigidbody>().useGravity = true;
                    i.gameObject.GetComponent<Rigidbody>().constraints = RigidbodyConstraints.None;
                    i.gameObject.GetComponent<BoxCollider>().enabled = true;
                    i.transform.parent = null;

                    s_targetShelfSlot.TryPlaceItemOntoShelf(i); //Always placing the top most item in the list

                    currentCarryAmount--;

                    if (currentCarryAmount < maxCarryAmount)
                    {
                        isAtMaxCarryCapacity = false;
                        Debug.Log("Yeah, I can lift more");
                    }

                    piz.collidee = null;
                }
            }
            else if (piz.collidee.GetComponent<CarryableItem>())
            {
                c_targetCarryableItem = piz.collidee.GetComponent<CarryableItem>();
                c_targetCarryableItem.GetComponent<Renderer>().material.color = Color.yellow;

                if (pi.actions.FindAction("Interact").WasPressedThisFrame() && !isAtMaxCarryCapacity)
                {
                    c_targetCarryableItem.GetComponent<Renderer>().material.color = Color.white;
                    HeldItems.Add(TryPickupItem(c_targetCarryableItem));

                    piz.collidee = null;
                }
            }
        }
        else if (pi.actions.FindAction("Interact").WasPressedThisFrame() && currentCarryAmount > 0)
		{
            b_hasStartedThrow = true;
        }
        else if (pi.actions.FindAction("Interact").WasReleasedThisFrame() && b_hasStartedThrow)
        {
            Debug.Log("Throwing");
            if (t_throwHeldDuration < 0.2f)
            {
                TryThrowItem(0);
            }
            else
            {
                TryThrowItem(t_throwHeldDuration * throwForce);
            }

            b_hasStartedThrow = false;
            t_throwHeldDuration = 0;
        }
        else if (b_hasStartedThrow)
		{
            t_throwHeldDuration += Time.deltaTime;
            //Debug.Log(t_throwHeldDuration);
        }
        
        if(!isLookingAtInteractable)
		{
            c_targetCarryableItem.gameObject.GetComponent<Renderer>().material.color = Color.white;
            s_targetShelfSlot.gameObject.GetComponent<Renderer>().material.color = Color.white;
            piz.collidee.GetComponent<Renderer>().material.color = Color.white;
            c_targetCarryableItem = null;
            s_targetShelfSlot = null;
        }
    }

	public CarryableItem TryPickupItem (CarryableItem item)
	{
        item.gameObject.GetComponent<Rigidbody>().useGravity = false;
        item.gameObject.GetComponent<Rigidbody>().constraints = RigidbodyConstraints.FreezePosition | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        item.gameObject.GetComponent<BoxCollider>().enabled = false;

        item.transform.parent = ItemHeldPosition;
        item.transform.position = ItemHeldPosition.position;

		if (currentCarryAmount > 0)
		{
			float tempYAdd = 0;

			for(int i = 0; i < HeldItems.Count; i++)
			{
                tempYAdd += HeldItems[i].transform.localScale.y * 2;
			}

			item.transform.position = new Vector3(ItemHeldPosition.position.x, ItemHeldPosition.position.y + tempYAdd, ItemHeldPosition.position.z);
		}

		currentCarryAmount++;

        if (currentCarryAmount == maxCarryAmount)
        {
            isAtMaxCarryCapacity = true;
            currentCarryAmount = maxCarryAmount;
            Debug.Log("At max carry capacity");
        }

        return item;
	}

    public void TryThrowItem (float throwStrength)
	{
        CarryableItem i = HeldItems[HeldItems.Count - 1];

        HeldItems.Remove(i);

        i.gameObject.GetComponent<Rigidbody>().useGravity = true;
        i.gameObject.GetComponent<Rigidbody>().constraints = RigidbodyConstraints.None;
        i.gameObject.GetComponent<BoxCollider>().enabled = true;

        i.transform.parent = null;

        i.gameObject.GetComponent<Rigidbody>().AddForce(pi.GetComponent<NewPlayerControls>().playerModel.transform.forward * throwStrength, ForceMode.Impulse);

        currentCarryAmount--;

        if(currentCarryAmount < maxCarryAmount)
		{
            isAtMaxCarryCapacity = false;
            Debug.Log("Yeah, I can lift more");
        }
    }
}