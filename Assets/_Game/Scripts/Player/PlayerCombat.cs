using UnityEngine;

public class PlayerCombat : MonoBehaviour
{
    public Animator animator;

    void Update()
    {
        bool hasSword = animator.GetBool("HasSwordAndShield");

        // Легка атака
        if (Input.GetMouseButtonDown(0) && hasSword)
        {
            animator.SetTrigger("LightAttack");
        }

        // Важка атака
        if (Input.GetMouseButtonDown(1) && hasSword)
        {
            animator.SetTrigger("HeavyAttack");
        }

        // Slash
        if (Input.GetKeyDown(KeyCode.Q) && hasSword)
        {
            animator.SetTrigger("Slash");
        }

        // Block
        animator.SetBool("IsBlocking", Input.GetKey(KeyCode.F) && hasSword);

        // Jump Attack
        if (Input.GetKeyDown(KeyCode.Space) && hasSword && !IsGrounded())
        {
            animator.SetTrigger("JumpAttack");
        }

        // Ground check
        animator.SetBool("IsGrounded", IsGrounded());
    }

    bool IsGrounded()
    {
        return Physics.Raycast(transform.position, Vector3.down, 1.2f);
    }
}