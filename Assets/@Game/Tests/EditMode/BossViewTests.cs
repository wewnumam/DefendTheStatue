using NUnit.Framework;
using ProjectTA.Module.Boss;
using UnityEngine;

namespace ProjectTA.Tests.EditMode
{
    /// <summary>
    /// The boss walks at the statue from its own Update tick, so its collider has to ride a body.
    /// With no Rigidbody2D it is a static collider: arrows test the spawn pose and the boss takes
    /// no hits while it is on the move.
    /// </summary>
    public class BossViewTests
    {
        [Test]
        public void SetPosition_PutsTheBossOnAKinematicBody()
        {
            GameObject go = new GameObject("BossUnderTest");

            try
            {
                BossView view = go.AddComponent<BossView>();
                view.SetPosition(new Vector2(7f, -3f));

                Rigidbody2D body = go.GetComponent<Rigidbody2D>();
                Assert.That(body, Is.Not.Null, "boss has no Rigidbody2D, so its collider stays static");
                Assert.That(body.bodyType, Is.EqualTo(RigidbodyType2D.Kinematic), "the controller drives the boss");
                Assert.That(body.gravityScale, Is.EqualTo(0f), "top-down: the boss must not fall");
                Assert.That(view.Position, Is.EqualTo(new Vector2(7f, -3f)));
                Assert.That(go.transform.position, Is.EqualTo(new Vector3(7f, -3f, 0f)));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
