using UnityEngine;

namespace FadeDistrict
{
    /// <summary>One man in the chair. Everything that makes him look and behave unlike the next one.</summary>
    public class Customer
    {
        public string name, about;
        public Color hair, brow, eyeTint = new(0.66f, 0.63f, 0.61f);
        public float curl;                 // 0 straight, 1 tightly coiled
        public float density = 1f;         // share of follicles that still grow
        public float recede;               // metres the temples have gone back
        public float forehead;             // metres the front hairline sits higher
        public float sideLength = 0.030f, topLength = 0.042f;
        public int usualCut = 1;           // index into FadeStyle.All
        public string great, fair, poor;   // what he says when he sees it

        public string Reaction(int score) => score >= 85 ? great : score >= 60 ? fair : poor;

        public static readonly Customer[] All =
        {
            new()
            {
                name = "Marcus", about = "Warehouse lead. In every other Friday.",
                hair = new Color(0.052f, 0.036f, 0.027f), brow = new Color(0.55f, 0.40f, 0.30f), usualCut = 1,
                great = "That's the one. Same time in two weeks.", fair = "It's alright. Clean up that side next time.", poor = "Man... I've got a hat in the truck."
            },
            new()
            {
                name = "Dre", about = "Skates the ditch behind 51st. Likes it sharp.",
                hair = new Color(0.016f, 0.013f, 0.012f), brow = new Color(0.10f, 0.07f, 0.05f), curl = 1f,
                sideLength = 0.016f, topLength = 0.024f, usualCut = 2,
                great = "Oh, that's crispy. Nobody's touching it.", fair = "Blend's a little heavy, but I'm good.", poor = "Nah. You're fixing this before I leave."
            },
            new()
            {
                name = "Mr. Reyes", about = "Runs the tyre shop. Keep it respectable.",
                hair = new Color(0.075f, 0.062f, 0.054f), brow = new Color(0.30f, 0.24f, 0.20f), curl = 0.15f, density = 0.86f,
                recede = 0.014f, forehead = 0.004f, sideLength = 0.026f, topLength = 0.032f, usualCut = 0,
                great = "Now that is a proper haircut.", fair = "Fine. My wife will have notes.", poor = "I've had better from my nephew."
            },
            new()
            {
                name = "Kenji", about = "Night shift cook. Thick hair, little patience.",
                hair = new Color(0.014f, 0.012f, 0.013f), brow = new Color(0.14f, 0.10f, 0.08f), sideLength = 0.036f, topLength = 0.050f, usualCut = 1,
                great = "Clean. Fast. I'm coming back.", fair = "Good enough for the kitchen.", poor = "I'm wearing the bandana all week."
            },
            new()
            {
                name = "Walt", about = "Retired lineman. Been getting the same cut since 1979.",
                hair = new Color(0.36f, 0.35f, 0.34f), brow = new Color(0.62f, 0.60f, 0.58f), density = 0.68f,
                recede = 0.020f, forehead = 0.010f, sideLength = 0.024f, topLength = 0.028f, usualCut = 0,
                great = "Well, would you look at that fella.", fair = "It'll grow. They always do.", poor = "Son, did you do that with your eyes shut?"
            }
        };
    }
}
