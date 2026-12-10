namespace TwoTails.Level1
{
    internal static class Level1DialogueLines
    {
        internal static readonly (string id, (string speaker, string text)[] lines)[] Sequences =
        {
            ("E02_01_JourneyStart", new[]
            {
                ("Fox", "I know Beaver lives somewhere up this mountain. He might know where the others are."),
                ("Monkey", "Up the mountain? Of course. Nobody ever lives somewhere convenient."),
                ("Fox", "Come on. The sooner we find him, the sooner we find everyone else."),
                ("Monkey", "Alright, alright. Lead the way!"),
            }),
            ("E02_02_RavineApproach", new[]
            {
                ("Fox", "Whoa, that's a long way down. But those rocks look big enough to jump across."),
                ("Monkey", "Those what? I can't see a thing! Are you kidding me?"),
                ("Fox", "Right... forgot about that. Just follow me."),
                ("Monkey", "You'd better not lead me off a cliff."),
                ("Fox", "Relax. I've got you."),
            }),
            ("E03_01_RavineCleared", new[]
            {
                ("Monkey", "Phew! Solid ground. I've missed you."),
                ("Fox", "See? That wasn't so bad."),
                ("Monkey", "Easy for you to say, Mr. Night Vision."),
                ("Fox", "Wait... is that a river ahead?"),
            }),
            ("E03_02_RiverApproach", new[]
            {
                ("Fox", "I'll head up there and get a better view. Think you can climb that wall?"),
                ("Monkey", "Finally, something I'm actually good at."),
                ("Fox", "Yeah, yeah, yeah..."),
            }),
            ("E03_03_RiverBank", new[]
            {
                ("Monkey", "I think I can jump across these stones. Can you see anything useful up there?"),
                ("Fox", "Hmm... there are some levers here. Wonder what they do."),
                ("Monkey", "Please don't flood the forest again."),
            }),
            ("E03_04_FirstStoneSwap", new[]
            {
                ("Monkey", "Hey! The stones moved!"),
                ("Fox", "Well, that's convenient."),
                ("Monkey", "Keep doing whatever you're doing. I'll jump across!"),
            }),
            ("E03_05_MonkeyCrossedRiver", new[]
            {
                ("Monkey", "Made it! There's a lift over here."),
                ("Fox", "Great! A ride would be nice."),
                ("Monkey", "Come on over. I'll pull it up for you."),
                ("Fox", "Best service in the forest."),
            }),
            ("E04_01_SeesawIntroduction", new[]
            {
                ("Monkey", "So... how are we supposed to get up there?"),
                ("Fox", "See that plank? It's like a seesaw. One of us could weigh down an end and lift the other up."),
                ("Monkey", "Are you calling me heavy?"),
                ("Fox", "I'm calling you helpful."),
            }),
            ("E04_02_FirstAnimalReachedPlatform", new[]
            {
                ("First Animal", "Hey, there's a crate up here! I'll push it down to you."),
                ("Other Animal", "Sure. Just make sure I'm not underneath it."),
            }),
            ("E04_03_SeesawCleared", new[]
            {
                ("Monkey", "Look at us. Professional seesaw engineers."),
                ("Fox", "Let's not put that on our resumes."),
                ("Fox", "Anyway, I think we need to get to higher ground."), 
                ("Fox", "Let's see if we can find anything else in front."),
            }),
            ("E04_04_GiantPineTree", new[]
            {
                ("Monkey", "That tree looks climbable. Can you check if there's anything useful around it?"),
                ("Fox", "There's a cave in the mountainside. Maybe you can reach it from up there."),
                ("Fox", "Watch your step up there."),
                ("Monkey", "Watching my step would be easier if I could actually see it."),
            }),
            ("E04_05_PressurePlateDiscovery", new[]
            {
                ("Fox", "Two pressure plates. Looks like both need to be pressed to lower the bridge."),
                ("Monkey", "One for you, one for me. Easy enough."),
            }),
            ("E04_06_BridgeFirstActivated", new[]
            {
                ("Monkey", "Hey, it worked!"),
                ("Fox", "Wait... who's going to keep the plates pressed while we cross?"),
                ("Monkey", "...I knew that was too easy."),
                ("Fox", "How about the crate just now? We could see waterwheel to bring it up."),
                ("Monkey", "Great. More heavy lifting."),
            }),
            ("E04_07_CrateHint", new[]
            {
                ("Fox", "Remember those crates from the seesaw? We could use them to hold down the plates."),
            }),
            ("E05_01_PondNoise", new[]
            {
                ("Fox", "Shh... did you hear that? Something's moving near the pond."),
                ("Monkey", "Please tell me it's something friendly."),
                ("Otter", "Heyy! Anyone there? This heavy log is getting me pinned down."),
                ("Fox", "Let's go check. Someone might need our help."),
            }),
            ("E06_01_OtterRescued", new[]
            {
                ("Otter", "Finally! I thought I'd be stuck here all night!"),
                ("Fox", "Are you alright?"),
                ("Otter", "A little wet, but that's never really been a problem for me."),
                ("Monkey", "Glad someone's enjoying all this water."),
                ("Fox", "Hey, Mr. Otter, do you know a way that leads to Beaver?"),
                ("Otter", "Oh, he is just right up there, not far away."),
                ("Otter", "Come on, hop onto this raft and I will take you across."),
            }),
            ("E06_02_OtterTransportCompleted", new[]
            {
                ("Fox", "Thanks, Otter! We couldn't have crossed without you."),
                ("Otter", "Anytime! Stay safe, you two."),
                ("Monkey", "Hope he won't charge us in the future."),
                ("Fox", "Come on, let's keep moving."),
            }),
            ("E08_01_LoggingDiscovery", new[]
            {
                ("Fox", "...Whoa. Look at all those trees. Humans did all this?"),
                ("Monkey", "Look at what? It's still dark, remember?"),
                ("Fox", "The trees... they're gone. Almost all of them."),
                ("Monkey", "...Oh."),
                ("Fox", "Come on. We need to find the others."),
                ("Monkey", "Yeah. Let's make sure everyone's safe."),
            }),
            ("E09_01_VineCrossing", new[]
            {
                ("Fox", "There are vines hanging across the gap. Think you can swing across?"),
                ("Monkey", "Absolutely. Can I see where I'm swinging? Absolutely not."),
                ("Fox", "I'll guide you. One vine at a time."),
                ("Monkey", "Alright. I trust you."),
            }),
            ("E09_02_LeverDiscovery", new[]
            {
                ("Monkey", "Hey! There's a lever over here. Wonder what it does."),
                ("Fox", "Maybe check before you pull it?"),
                ("Monkey", "Where's the fun in that?"),
            }),
            ("E10_01_BeaverFound", new[]
            {
                ("Beaver", "Hey! What are you two doing all the way up here? You look exhausted."),
                ("Monkey", "Cliffs... rivers... trees... more cliffs..."),
                ("Fox", "The flood separated everyone. We've been looking for the others, but we don't know where they are."),
                ("Beaver", "The flood? Is everyone alright?"),
                ("Fox", "We found Otter, but some of our friends are still missing. We were hoping you might know something."),
                ("Beaver", "I see. Alright, count me in. Let's head back together."),
                ("Monkey", "Please tell me there's a shortcut."),
                ("Beaver", "Of course there is."),
                ("Monkey", "...You've got to be kidding me."),
                ("Fox", "Come on, you two. Everyone's waiting for us."),
            }),
        };
    }
}
