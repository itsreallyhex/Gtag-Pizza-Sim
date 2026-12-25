using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;

namespace GtagPizzaSim
{
    // FNAF 6's cartoons, the narrator over one picture to each line: the "Retro Intro" between the opening and Monday, where
    // he sells the franchise, and the certificates that end the week.
    // On a cinema screen in the dark, so its pans and zooms don't move the player's whole view.
    public sealed class SlideShow
    {
        public enum Shot { Still, Zoom, Pan }

        // each line, which is also its picture's name, and how the game moves that picture
        public static readonly (string Line, Shot Shot)[] Intro =
        {
            ("01-ItsaNewDay", Shot.Pan), ("02-TimetoTakeCareer", Shot.Still), ("03-Youvesaved", Shot.Zoom),
            ("04-Gamble", Shot.Still), ("05-ManagementB", Shot.Still), ("05b-Anyone", Shot.Zoom),
            ("06-Everyone", Shot.Pan), ("07-Safe", Shot.Still), ("08-Investment", Shot.Still),
            ("09-Moneyleft", Shot.Pan), ("10-Buy", Shot.Zoom), ("11-TakeaLook", Shot.Still),
            ("12-Atmosphere", Shot.Still), ("13-Atmosphere2", Shot.Still), ("14-Entertainment", Shot.Still),
            ("15-Entertainment2", Shot.Pan), ("16-Bonus", Shot.Still), ("17-Bonus2", Shot.Still),
            ("18-Bonus3", Shot.Pan), ("19-Health", Shot.Still), ("20-Health2", Shot.Still), ("21-Health3", Shot.Still),
            ("22-Liability", Shot.Still), ("23-Liability2", Shot.Still), ("24-Liability3", Shot.Still),
            ("25-Liability4", Shot.Still), ("26-Liability5", Shot.Still), ("27-end", Shot.Still), ("28-end2", Shot.Still),
        };

        public static readonly (string Line, Shot Shot)[] Good =
        {
            ("Good-1", Shot.Pan), ("Good-2", Shot.Still), ("Good-3", Shot.Zoom), ("Good-4", Shot.Still),
        };

        public static readonly (string Line, Shot Shot)[] Mediocre =
        {
            ("Mediocre-1", Shot.Pan), ("Mediocre-2", Shot.Still), ("Mediocre-3", Shot.Zoom), ("Mediocre-4", Shot.Still),
        };

        public static readonly (string Line, Shot Shot)[] Bankruptcy =
        {
            ("Bankruptcy-1", Shot.Pan), ("Bankruptcy-2", Shot.Still), ("Bankruptcy-3", Shot.Zoom), ("Bankruptcy-4", Shot.Still),
            ("Bankruptcy-5", Shot.Still), ("Bankruptcy-6", Shot.Zoom), ("Bankruptcy-7", Shot.Still),
        };

        public static readonly (string Line, Shot Shot)[] Blacklisted =
        {
            ("Blacklist-1", Shot.Still), ("Blacklist-2", Shot.Still), ("Blacklist-3", Shot.Zoom), ("Blacklist-4", Shot.Still), ("Blacklist-5", Shot.Still),
        };

        public static readonly (string Line, Shot Shot)[] Insane =
        {
            ("Insanity-1", Shot.Pan), ("Insanity-2", Shot.Still), ("Insanity-3", Shot.Still), ("Insanity-4", Shot.Still),
        };

        // FNAF 6's numbers
        const float MusicFirst = 0.5f;
        const float MusicUnderVoice = 0.25f;
        const float BeforeFirstLine = 1f;
        const float FadeTime = 4.25f;         // in, and out after a certificate
        const float ZoomPerSecond = 0.02f;
        const float PanWide = 1.2f;           // a panned picture is stretched this much
        const float PanHigh = 1.1f;
        const float PanFrom = 200f / 1920f;   // of the screen's width right of centre
        const float PanPerSecond = 50f / 1920f;
        const float DarkAfter = 2f;           // after the intro's last click

        // 60 degrees wide: a cinema's middle rows
        const float Distance = 3.5f;
        static readonly Vector2 ScreenSize = new Vector2(4f, 2.25f);
        const float DarkRoom = 40f;           // inside the far clip

        const float SkipHold = 1f;
        const float PromptFor = 6f;

        readonly (string Line, Shot Shot)[] slides;
        readonly Transform root;
        readonly Transform screen;
        readonly Material picture = MaterialUtilities.Unlit(Color.black);
        readonly Material dark = MaterialUtilities.Unlit(Color.black);
        readonly Material barFill = MaterialUtilities.Unlit(Crt.Line);
        readonly Pictures pictures;
        readonly AudioSource voice;
        readonly AudioSource music;
        readonly TextMeshPro prompt;
        readonly HoldBar skip;
        readonly Press trigger = new Press();

        // head: where the player's head will be; the screen stands in front of it, along +Z
        public SlideShow(Vector3 head, (string Line, Shot Shot)[] slides)
        {
            this.slides = slides;
            pictures = new Pictures(slides == Intro ? "Intro" : slides[0].Line.Split('-')[0]);
            root = new GameObject("GtagPizzaSim_SlideShow").transform;
            root.position = head;
            dark.SetFloat("_Cull", 0f);   // seen from inside
            MaterialUtilities.Primitive(PrimitiveType.Cube, dark, root).localScale = Vector3.one * DarkRoom;
            screen = MaterialUtilities.Quad(root, picture, Vector3.forward * Distance, ScreenSize);
            Vector3 below = new Vector3(0f, -ScreenSize.y / 2f - 0.2f, Distance);
            prompt = TextUtilities.Label(root, "HOLD THE TRIGGER TO SKIP", 0.9f, new Vector2(3f, 0.2f), below, color: Crt.Dim);
            skip = new HoldBar(root, barFill, below + Vector3.down * 0.12f, new Vector2(1.2f, 0.025f), SkipHold);
            voice = Voices.Source(root.gameObject);
            music = Voices.Source(root.gameObject, true);
        }

        public Vector3 Screen => screen.position;

        // All of it while the screen is black, so nothing hitches while it plays.
        public IEnumerator Load()
        {
            music.clip = Voices.Clip("Music", "Forgotton Sunday Show");
            foreach (var slide in slides) Voices.Clip("Narrator", slide.Line);
            yield return pictures.Load(slides.Select(s => s.Line));
        }

        public IEnumerator Play()
        {
            float started = Time.time;
            music.volume = MusicFirst;
            music.Play();
            bool skipped = false;
            for (int i = 0; i < slides.Length && !skipped; i++)
            {
                float shown = Time.time;
                bool said = false;
                picture.mainTexture = pictures[slides[i].Line];
                while (!skipped)
                {
                    float played = Time.time - started;
                    if (!said && played >= BeforeFirstLine)
                    {
                        said = true;
                        music.volume = MusicUnderVoice;
                        Voices.PlayOn(voice, "Narrator", slides[i].Line);
                        LogManager.Info("slide: " + slides[i].Line);
                    }
                    else if (said && !voice.isPlaying) break;
                    picture.color = Color.white * Mathf.Clamp01(played / FadeTime);
                    Frame(slides[i].Shot, Time.time - shown);
                    skipped = Skip(played);
                    yield return null;
                }
            }
            LogManager.Info(skipped ? "slides skipped" : "slides over");
            voice.Stop();
            prompt.gameObject.SetActive(false);
            skip.Tick(false, false);   // empties the bar
            // the intro stops dead, on its tape's click; a certificate fades with its music
            for (float left = slides == Intro || skipped ? 0f : 1f; left > 0f; left -= Time.deltaTime / FadeTime)
            {
                picture.color = Color.white * left;
                music.volume = MusicUnderVoice * left;
                yield return null;
            }
            music.Stop();
            screen.gameObject.SetActive(false);
            if (slides != Intro) yield break;
            Voices.Play("Sfx", "tapeplay");   // stop4
            yield return new WaitForSeconds(DarkAfter);
        }

        public void Dispose()
        {
            Object.Destroy(root.gameObject);
            pictures.Dispose();
            MaterialUtilities.Destroy(picture, dark, barFill);
        }

        bool Skip(float played)
        {
            ControllerInputPoller poller = ControllerInputPoller.instance;
            bool held = Pointer.Held(poller);
            prompt.gameObject.SetActive(held || played < PromptFor);
            return skip.Tick(trigger.Down(held), held);
        }

        // Moves the picture inside the screen: size is the picture's against the screen, right how far its middle is off.
        void Frame(Shot shot, float t)
        {
            Vector2 size = shot == Shot.Pan ? new Vector2(PanWide, PanHigh) : Vector2.one * (shot == Shot.Zoom ? 1f + ZoomPerSecond * t : 1f);
            float right = shot == Shot.Pan ? PanFrom - PanPerSecond * t : 0f;
            picture.mainTextureScale = new Vector2(1f / size.x, 1f / size.y);
            picture.mainTextureOffset = new Vector2(0.5f - (0.5f + right) / size.x, 0.5f - 0.5f / size.y);
        }
    }
}
