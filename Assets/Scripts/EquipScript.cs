using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static ChargeThrow;

public class EquipScript : MonoBehaviour
{
    [Header("References")]
    public Transform attackPoint;
    public Transform PlayerTransform;
    public GameObject Hammer;
    public Camera Camera;
    private ItemFloat itemFloatScript;
    public float throwForwardForce = 5f;
    public float throwUpwardForce = 2f;
    public float range = 2.5f;
    public float pickupAimRadius = 0.5f;

    [Header("Floating UI Prompt")]
    public GameObject promptCanvas;
    public Vector3 promptOffset = new Vector3(0, 0.5f, 0);
    public float fadeSpeed = 5f;

    private CanvasGroup promptCanvasGroup;
    private float targetAlpha = 0f;

    public bool isEquipped = false; // State tracking variable to prevent equipping and unequipping in the same frame
    public bool readyToThrow; //looking to see when the player is holding, if holding before throw then true, if holding after catch, then false
    public float strengthModifier = 0; //strength modifier will add a fraction of the original force ontop of the original throw to allow it to be thrown even higher
    private bool isInCatchZone = false;
    private bool isInPerfectZone = false;
    private float downwardVelocity;
    private bool catchTimer = false;
    private float timer = 0f;
    public ChargeThrow chargeThrow;

    void Start() // Start is called before the first frame update
    {
	    isEquipped = false;
        Hammer.GetComponent<Rigidbody>().isKinematic = false;
        itemFloatScript = Hammer.GetComponent<ItemFloat>();
	    itemFloatScript.isHeld = false;
        itemFloatScript.ResetLandingState();
	    readyToThrow = true;

        if (promptCanvas != null)
        {
            promptCanvasGroup = promptCanvas.GetComponent<CanvasGroup>();
            if (promptCanvasGroup == null)
            {
                promptCanvasGroup = promptCanvas.AddComponent<CanvasGroup>();
            }

            promptCanvas.transform.SetParent(null);

            promptCanvasGroup.alpha = 0f;
            targetAlpha = 0f;
            promptCanvas.SetActive(true);
        }
    }

    void Update() { // Update is called once per frame
        if (catchTimer)
        {
            timer += Time.deltaTime;
            if (timer <= 2)
            {
                timer = 0;
                catchTimer = false;
            }
            else if (timer <= 7)
            {
                downwardVelocity = downwardVelocity * (timer - 2);
                // take timer, subtract 2, find how close timer was to 7 and get a percent of velocity based on that
                timer = 0;
                catchTimer = false;
            }
            else if (timer >= 10)
            {
                // end turn
                timer = 0;
                catchTimer = false;
            }
        }
        if (Keyboard.current.eKey.wasPressedThisFrame) {
            if (isEquipped) { // If we are holding it, press E to throw it
                DropObject();
            } else { // If hands are empty, press E to try and pick it up
                EquipObject();
            }
        }

		if (isEquipped && readyToThrow) {
	    	if(Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) {
	  			ReadyThrow();
	    	}
    	} else if (!isEquipped) { //add a check for if the hammer has hit the ground
	    	if(Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) {
	  			Catch();
	    	}
    	}

        HandleFloatingPrompt();
    }

    private void HandleFloatingPrompt()
    {
        if (promptCanvas == null || promptCanvasGroup == null) return;

        bool showPrompt = false;

        // Proximity check: Check if the player is physically close to the hammer
        if (!isEquipped && PlayerTransform != null && Hammer != null)
        {
            float distanceToHammer = Vector3.Distance(PlayerTransform.position, Hammer.transform.position);

            // If inside the proximity pickup range, show the prompt
            if (distanceToHammer <= range)
            {
                showPrompt = true;

                // Snap the prompt right above the hammer
                promptCanvas.transform.position = Hammer.transform.position + promptOffset;

                // Keep the prompt aligned with the camera screen so it stays flat and legible
                promptCanvas.transform.rotation = Camera.transform.rotation;
            }
        }

        // Set target opacity based on distance calculation
        targetAlpha = showPrompt ? 1f : 0f;

        // Smoothly transition alpha
        promptCanvasGroup.alpha = Mathf.MoveTowards(promptCanvasGroup.alpha, targetAlpha, fadeSpeed * Time.deltaTime);

        // Turn off interaction physics overhead when invisible
        if (promptCanvasGroup.alpha <= 0.01f && targetAlpha == 0f)
        {
            promptCanvasGroup.blocksRaycasts = false;
            promptCanvasGroup.interactable = false;
        }
        else
        {
            promptCanvasGroup.blocksRaycasts = true;
            promptCanvasGroup.interactable = true;
        }
    }


    public void SetCatchZone(bool state)
    {
        if (isEquipped && state) return; // Don't trigger while holding
        isInCatchZone = state;
    }

    public void SetPerfectZone(bool state)
    {
        if (isEquipped && state) return; // Don't trigger while holding
        isInPerfectZone = state;
    }

    void DropObject() { //player drops the hammer on the ground
        isEquipped = false; // Update state

        if (itemFloatScript != null) {
            itemFloatScript.isHeld = false;
            itemFloatScript.ResetLandingState();
        }

        Hammer.transform.SetParent(null);
        
        Rigidbody hammerRb = Hammer.GetComponent<Rigidbody>();
        hammerRb.isKinematic = false;
        hammerRb.useGravity = true;
        
        // Reset old speeds
        hammerRb.linearVelocity = Vector3.zero; 
        hammerRb.angularVelocity = Vector3.zero;
        
        Vector3 tossDirection = (Camera.transform.forward * throwForwardForce) + (Vector3.up * throwUpwardForce);
        hammerRb.AddForce(tossDirection, ForceMode.Impulse);
		hammerRb.AddTorque(Camera.transform.right * 1f, ForceMode.Impulse);
    }

    void EquipObject() { //player can grab the item from the ground
		RaycastHit hit;
		if (Physics.SphereCast(Camera.transform.position, pickupAimRadius, Camera.transform.forward, out hit, range)) {
            isEquipped = true; // Update state

            if (itemFloatScript != null) {
                itemFloatScript.isHeld = true;
	        	itemFloatScript.ResetLandingState();
                itemFloatScript.enabled = true; // Make sure it's active when held if needed
            }

            Hammer.GetComponent<Rigidbody>().isKinematic = true;
            Hammer.transform.position = PlayerTransform.transform.position;
            Quaternion rotationOffset = Quaternion.Euler(-110f, -10f, 20f); 
            Hammer.transform.rotation = PlayerTransform.transform.rotation * rotationOffset;
            Hammer.transform.SetParent(PlayerTransform);
		}
    }

    private void ReadyThrow() { //player throws the hammer up in the air to be caught
        if (chargeThrow != null)
        {
            chargeThrow.StartQTE();
        }
        else
        {
            Debug.LogWarning("ChargeThrow reference is not assigned in the Inspector!");
        }
        readyToThrow = false;
        isEquipped = false;
    }

    public void LaunchHammer(float precision) {
    	float throwUpwardForce = 25f * precision; //change this to change the height the hammer will be thrown

    	if (itemFloatScript != null) {
      	    itemFloatScript.isHeld = false;
      	    itemFloatScript.ResetLandingState();
    	}

    	Hammer.transform.SetParent(null);
        
    	Rigidbody hammerRb = Hammer.GetComponent<Rigidbody>();
    	hammerRb.isKinematic = false;
    	hammerRb.useGravity = true;
        
    	// Reset old speeds
    	hammerRb.linearVelocity = Vector3.zero; 
    	hammerRb.angularVelocity = Vector3.zero;
        
    	Vector3 tossDirection = (Camera.transform.forward) + (Vector3.up * throwUpwardForce); //hammer throw direction
    	hammerRb.AddForce(tossDirection, ForceMode.Impulse); //hammer throw power
    	hammerRb.AddTorque(Camera.transform.right * 1f, ForceMode.Impulse); //hammer spin
    }

    private void Catch() { //player catches the item once it reaches their catch range
        // first check the downward velocity of the hammer
        Rigidbody hammerRb = Hammer.GetComponent<Rigidbody>();
        downwardVelocity = Mathf.Max(0f, -hammerRb.linearVelocity.y);

        if (isInCatchZone) {
            isEquipped = true; // Update state

            if (itemFloatScript != null) {
                itemFloatScript.isHeld = true;
                itemFloatScript.ResetLandingState();
                itemFloatScript.enabled = true; // Make sure it's active when held if needed
            }

            Hammer.GetComponent<Rigidbody>().isKinematic = true;
            Hammer.transform.position = PlayerTransform.transform.position;
            Quaternion rotationOffset = Quaternion.Euler(-110f, -10f, 20f);
            Hammer.transform.rotation = PlayerTransform.transform.rotation * rotationOffset;
            Hammer.transform.SetParent(PlayerTransform);

            if (isInPerfectZone) {
                //give 100% (and maybe a small bonus) for catching the hammer perfectly
                Debug.Log("Perfect Catch!");
                downwardVelocity = downwardVelocity * 1.5f;
            } else {
                // calculate how far the hammer was from the perfect zone and give a percentage of the power for the swing
                Debug.Log("Git Gud");
            }
            Debug.Log(downwardVelocity);

            swingHammer();
        }
    }

    private void swingHammer()
    {
        // wait 1.5 seconds before downward velocity begins going down
        // give 3 seconds before all downward momentum is lost
        // 7.5 seconds before turn is lost entirely
        // the whole turn +throw should be about 15 seconds tops
        readyToThrow = true;
    }

    private void MissedCatch() {
		//create another class for when the hammer hits the ground and needs reset/ passed to the next player
		
		readyToThrow = true;
    }
	
    private void ProximityDetector() {
		//create another class that will warn the player that they are getting close/leaving the area where the hammer is going to fall, maybe puts an indicator on the ground on where its going to fall

    }

    //create another class or file that calculates the velocity of the hammer as it falls
}
