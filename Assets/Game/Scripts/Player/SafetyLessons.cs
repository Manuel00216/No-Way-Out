using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HollowHalls
{
    // One safety lesson in each level: a green paper beside Guidance's note. Once picked up it
    // stays in the journal (J, then Tab). After the level, SafetyQuizScreen asks three questions.
    // Facts follow Red Cross, WHO and government emergency guidance; see Docs/AssetCredits.md.
    public static class SafetyLessons
    {
        public const int Count = 5;
        public const int CoinsPerAnswer = 5;

        public readonly struct Words
        {
            readonly string english, tagalog;
            public Words(string english, string tagalog) { this.english = english; this.tagalog = tagalog; }
            public string Shown => HudKit.T(english, tagalog);
        }

        public sealed class Question
        {
            public Words Ask, Why;
            public Words[] Choices;
            // Which choice is right, 0 to 3.
            public int Right;
        }

        public sealed class Lesson
        {
            public Words Title, Text;
            public Question[] Questions;
        }

        static Words W(string english, string tagalog) => new Words(english, tagalog);

        static Question Q(Words ask, int right, Words why, params Words[] choices) =>
            new Question { Ask = ask, Right = right, Why = why, Choices = choices };

        static readonly Lesson[] Lessons =
        {
            new Lesson
            {
                Title = W("Hiding from danger", "Pagtatago sa panganib"),
                Text = W("• Hide where you cannot be seen. Lock or block the door.\n• Silence your phone, including vibrate.\n• Stay quiet and still.\n• Come out only when you are sure it is safe.\n• Call 911 as soon as you can do it safely.",
                    "• Magtago kung saan hindi ka makikita. Ikandado o harangan ang pinto.\n• Patahimikin ang telepono, pati ang vibrate.\n• Manahimik at huwag gumalaw.\n• Lumabas lamang kapag sigurado kang ligtas na.\n• Tumawag sa 911 kapag ligtas nang gawin."),
                Questions = new[]
                {
                    Q(W("Footsteps are coming while you hide in a closet. What do you do?", "May paparating na yabag habang nagtatago ka sa aparador. Ano ang gagawin mo?"),
                        1, W("Noise and movement give your hiding place away.", "Ang ingay at galaw ang magbubunyag sa taguan mo."),
                        W("Run out right away", "Tumakbo agad palabas"), W("Stay quiet until they are gone", "Manahimik hanggang makaalis sila"),
                        W("Shout for help", "Sumigaw ng saklolo"), W("Peek out with your flashlight", "Sumilip gamit ang flashlight")),
                    Q(W("What should you do with your phone while hiding?", "Ano ang gagawin mo sa telepono habang nagtatago?"),
                        2, W("A ring or even a buzz can be heard.", "Maririnig ang tunog, kahit ang vibrate."),
                        W("Turn the volume up", "Lakasan ang tunog"), W("Play music to stay calm", "Magpatugtog para kumalma"),
                        W("Silence it, including vibrate", "Patahimikin, pati ang vibrate"), W("Use its light to look around", "Gamitin ang ilaw para tumingin-tingin")),
                    Q(W("Which is the best hiding place?", "Alin ang pinakamahusay na taguan?"),
                        0, W("You want to be unseen, behind something solid or a locked door.", "Dapat hindi ka makita at may matibay na harang o nakakandadong pinto."),
                        W("Out of sight, behind a door you can lock", "Hindi kita, sa likod ng pintong makakandado"), W("The middle of an open hallway", "Gitna ng bukas na pasilyo"),
                        W("Beside a large glass window", "Tabi ng malaking salaming bintana"), W("On the stairs", "Sa hagdan")),
                }
            },
            new Lesson
            {
                Title = W("First aid for wounds", "Paunang lunas sa sugat"),
                Text = W("• Press firmly on a bleeding wound with a clean cloth and keep pressing.\n• If blood soaks through, add another cloth on top.\n• Wash a bite with soap and running water for 15 minutes.\n• See a doctor for any bite that breaks the skin: it may need shots.\n• Call 911 if the bleeding will not stop.",
                    "• Idiin nang mariin ang malinis na tela sa dumudugong sugat at huwag bitawan.\n• Kung tumagos ang dugo, magpatong ng isa pang tela.\n• Hugasan ang kagat gamit ang sabon at dumadaloy na tubig nang 15 minuto.\n• Magpatingin sa doktor kapag nasugatan ng kagat: baka kailangan ng bakuna.\n• Tumawag sa 911 kapag ayaw tumigil ang dugo."),
                Questions = new[]
                {
                    Q(W("Your arm is bleeding badly. What do you do first?", "Malakas ang pagdurugo ng braso mo. Ano ang una mong gagawin?"),
                        3, W("Direct pressure is the fastest way to slow bleeding.", "Ang tuwirang pagdiin ang pinakamabilis na pampabagal ng dugo."),
                        W("Wait and see if it stops", "Maghintay kung titigil"), W("Put ice cream or toothpaste on it", "Lagyan ng sorbetes o toothpaste"),
                        W("Shake your arm", "Iwagwag ang braso"), W("Press firmly on it with a clean cloth", "Diinan gamit ang malinis na tela")),
                    Q(W("Something has bitten you and broken the skin. What do you do?", "May kumagat sa iyo at nagkasugat. Ano ang gagawin mo?"),
                        1, W("Long washing removes germs, including rabies; a doctor decides on shots.", "Ang matagal na paghuhugas ay nag-aalis ng mikrobyo, pati rabies; doktor ang magpapasya sa bakuna."),
                        W("Cover it and forget it", "Takpan at kalimutan"), W("Wash with soap and water for 15 minutes, then see a doctor", "Hugasan ng sabon at tubig nang 15 minuto, saka magpadoktor"),
                        W("Suck the wound", "Sipsipin ang sugat"), W("Rub soil on it", "Pahiran ng lupa")),
                    Q(W("The cloth on the wound is soaked with blood. What now?", "Basang-basa na ng dugo ang tela sa sugat. Ano na?"),
                        0, W("Lifting the first cloth can restart the bleeding.", "Kapag inangat ang unang tela, maaaring dumugo ulit."),
                        W("Add another cloth on top and keep pressing", "Magpatong ng tela at patuloy na diinan"), W("Remove it and look at the wound often", "Tanggalin at madalas silipin ang sugat"),
                        W("Stop pressing", "Tigilan ang pagdiin"), W("Rinse the cloth and reuse it", "Banlawan ang tela at gamitin ulit")),
                }
            },
            new Lesson
            {
                Title = W("Your emergency go bag", "Ang iyong go bag"),
                Text = W("• Keep a bag ready for at least 3 days.\n• Water comes first: about 4 liters per person each day.\n• Food that does not spoil.\n• Flashlight, extra batteries, radio and whistle.\n• First aid kit, medicine and copies of important papers.",
                    "• Maghanda ng bag na sapat sa hindi bababa sa 3 araw.\n• Tubig muna: mga 4 na litro bawat tao kada araw.\n• Pagkaing hindi napapanis.\n• Flashlight, ekstrang baterya, radyo at pito.\n• First aid kit, gamot at kopya ng mahahalagang papeles."),
                Questions = new[]
                {
                    Q(W("Your friend has been hiding with no food or water. What does he need first?", "Nagtatago ang kaibigan mo nang walang pagkain at tubig. Ano ang una niyang kailangan?"),
                        2, W("People can last far longer without food than without water.", "Mas matagal makakatiis ang tao nang walang pagkain kaysa walang tubig."),
                        W("Chips", "Tsitsirya"), W("A phone game", "Laro sa telepono"),
                        W("Clean water", "Malinis na tubig"), W("New clothes", "Bagong damit")),
                    Q(W("About how much water should you keep per person for one day?", "Mga gaano karaming tubig ang dapat ihanda bawat tao sa isang araw?"),
                        1, W("It covers drinking and basic washing.", "Para sa pag-inom at simpleng paglilinis."),
                        W("One cup", "Isang tasa"), W("About 4 liters", "Mga 4 na litro"),
                        W("Half a liter", "Kalahating litro"), W("None, find it later", "Wala, saka na maghanap")),
                    Q(W("Which food belongs in a go bag?", "Aling pagkain ang dapat nasa go bag?"),
                        3, W("It must stay safe to eat without a refrigerator.", "Dapat ligtas pa rin kainin kahit walang refrigerator."),
                        W("Fresh fish", "Sariwang isda"), W("Ice cream", "Sorbetes"),
                        W("Cooked rice", "Lutong kanin"), W("Canned goods and biscuits", "De-lata at biskwit")),
                }
            },
            new Lesson
            {
                Title = W("Know your way out", "Alamin ang daan palabas"),
                Text = W("• Look for the evacuation map and exit signs.\n• Know at least two ways out.\n• Use the stairs, never the elevator.\n• Go to the assembly area outside and stay there.\n• Do not go back in until it is declared safe.",
                    "• Hanapin ang evacuation map at mga exit sign.\n• Alamin ang hindi bababa sa dalawang daan palabas.\n• Maghagdan, huwag mag-elevator.\n• Pumunta sa assembly area sa labas at manatili roon.\n• Huwag bumalik sa loob hangga't hindi idinedeklarang ligtas."),
                Questions = new[]
                {
                    Q(W("Why should you know two ways out of a building?", "Bakit dapat alam mo ang dalawang daan palabas ng gusali?"),
                        0, W("An emergency can block the way you usually take.", "Maaaring maharangan ng sakuna ang dati mong dinaraanan."),
                        W("One of them may be blocked", "Maaaring barado ang isa"), W("To arrive late", "Para mahuli sa pagdating"),
                        W("So you can use both at once", "Para sabay magamit"), W("It is not needed", "Hindi naman kailangan")),
                    Q(W("The building must be emptied. How do you get downstairs?", "Kailangang lisanin ang gusali. Paano ka bababa?"),
                        2, W("An elevator can stop and trap you.", "Maaaring huminto ang elevator at ma-trap ka."),
                        W("By elevator", "Mag-elevator"), W("By jumping from a window", "Tumalon sa bintana"),
                        W("By the stairs", "Maghagdan"), W("Wait on your floor and tell no one", "Maghintay sa palapag nang walang pinagsasabihan")),
                    Q(W("You are safely outside. What next?", "Ligtas ka nang nakalabas. Ano ang susunod?"),
                        1, W("Going back puts you in danger and confuses the headcount.", "Mapapahamak ka kapag bumalik at magugulo ang bilang ng mga tao."),
                        W("Go back for your things", "Balikan ang gamit"), W("Go to the assembly area and stay there", "Pumunta sa assembly area at manatili"),
                        W("Go home without telling anyone", "Umuwi nang walang pinagsasabihan"), W("Block the doorway to watch", "Humarang sa pinto para manood")),
                }
            },
            new Lesson
            {
                Title = W("Deciding under pressure", "Pagpapasya sa ilalim ng presyon"),
                Text = W("• Stop and take a slow breath.\n• Look around and think about your choices.\n• Make a simple plan, then act.\n• Help others only if you can do it safely.\n• In the Philippines, call 911 for help.",
                    "• Huminto at huminga nang dahan-dahan.\n• Tumingin sa paligid at pag-isipan ang mga pagpipilian.\n• Gumawa ng simpleng plano, saka kumilos.\n• Tumulong sa iba kung ligtas itong gawin.\n• Sa Pilipinas, tumawag sa 911 para humingi ng tulong."),
                Questions = new[]
                {
                    Q(W("You are scared and time is running out. What is the best first step?", "Takot ka at paubos na ang oras. Ano ang pinakamainam na unang hakbang?"),
                        3, W("A calm moment helps you avoid a dangerous mistake.", "Ang sandaling pagkalma ay umiiwas sa delikadong pagkakamali."),
                        W("Run anywhere", "Tumakbo kahit saan"), W("Give up", "Sumuko"),
                        W("Argue about whose fault it is", "Magtalo kung sino ang may sala"), W("Take a breath and think of a plan", "Huminga at mag-isip ng plano")),
                    Q(W("Which number do you call for emergencies in the Philippines?", "Anong numero ang tatawagan sa emergency sa Pilipinas?"),
                        1, W("911 reaches police, fire, medical and rescue help.", "Nakakaabot ang 911 sa pulis, bumbero, medikal at rescue."),
                        W("411", "411"), W("911", "911"),
                        W("000", "000"), W("123456", "123456")),
                    Q(W("You and your friend are finally out of danger. What do you do?", "Wala na kayo sa panganib ng kaibigan mo. Ano ang gagawin ninyo?"),
                        0, W("Responders need to know who is still at risk.", "Kailangang malaman ng rescuers kung sino pa ang nanganganib."),
                        W("Get help and report what happened", "Humingi ng tulong at iulat ang nangyari"), W("Go back in alone", "Bumalik mag-isa sa loob"),
                        W("Keep it a secret", "Ilihim ito"), W("Post rumors online", "Magkalat ng tsismis online")),
                }
            },
        };

        public static Lesson For(int level) => Lessons[Mathf.Clamp(level, 1, Count) - 1];

        // ---------------- what the player has found and answered ----------------

        public static bool IsLessonId(string id) => id != null && id.EndsWith(".lesson", System.StringComparison.Ordinal);
        static string FoundKey(int level) => "NoWayOut.Lesson." + level;
        public static bool Found(int level) => PlayerPrefs.GetInt(FoundKey(level), 0) == 1;

        public static void Remember(int level)
        {
            PlayerPrefs.SetInt(FoundKey(level), 1);
            PlayerPrefs.Save();
        }

        // The levels whose lesson is in the journal.
        public static List<int> InJournal() => Enumerable.Range(1, Count).Where(Found).ToList();

        public static int Coins => PlayerPrefs.GetInt("NoWayOut.Coins", 0);

        // Coins for a right answer, once only for each question. Returns how many were given.
        public static int Reward(int level, int question)
        {
            string claim = "NoWayOut.QuizClaim.l" + level + ".q" + (question + 1);
            if (PlayerPrefs.HasKey(claim)) return 0;
            PlayerPrefs.SetInt(claim, 1);
            PlayerPrefs.SetInt("NoWayOut.Coins", Coins + CoinsPerAnswer);
            PlayerPrefs.Save();
            return CoinsPerAnswer;
        }

        // ---------------- the paper in the world ----------------

        public static PickupInteractable[] Place(LevelOneGame game, PickupInteractable[] placed)
        {
            int level = game.LevelNumber;
            if (level < 1 || level > Count) return placed;
            var own = game.GetComponentsInChildren<PickupInteractable>(true)
                .Where(p => p != null && game.IsContentIdAllowed(p.ItemId)).ToArray();
            var anchor = own.FirstOrDefault(p => p.ItemId == "l" + level + ".guidance_note");
            var sheet = anchor == null ? null : anchor.GetComponentInChildren<MeshRenderer>(true);
            if (sheet == null) { Debug.LogWarning("[Safety lesson] No Guidance note to lie beside in level " + level); return placed; }

            var root = new GameObject("Safety lesson");
            root.transform.SetParent(anchor.transform.parent, false);
            root.transform.SetPositionAndRotation(FriendTrail.Spot(anchor.transform.position, own), Quaternion.Euler(0, -9f, 0));
            var pickup = root.AddComponent<PickupInteractable>();
            pickup.Configure("l" + level + ".lesson", null, "safety lesson");
            var reach = root.GetComponent<SphereCollider>();
            reach.radius = .22f;
            reach.isTrigger = true;

            Material Paint(Color colour)
            {
                var material = new Material(sheet.sharedMaterial);
                material.SetTexture("_BaseMap", Texture2D.whiteTexture);
                material.SetColor("_BaseColor", colour);
                return material;
            }
            var white = Paint(new Color(.93f, .94f, .9f));
            var green = Paint(new Color(.07f, .46f, .26f));
            var grey = Paint(new Color(.35f, .38f, .38f));
            // A white leaflet with a green cross band and a few lines of print.
            Part(root.transform, Vector3.zero, new Vector3(.15f, .006f, .2f), white);
            Part(root.transform, new Vector3(0f, .0035f, .07f), new Vector3(.15f, .002f, .06f), green);
            Part(root.transform, new Vector3(0f, .0048f, .07f), new Vector3(.036f, .001f, .011f), white);
            Part(root.transform, new Vector3(0f, .0048f, .07f), new Vector3(.011f, .001f, .036f), white);
            for (int line = 0; line < 4; line++)
                Part(root.transform, new Vector3(-.006f, .0035f, .015f - line * .027f), new Vector3(.11f - (line % 2) * .02f, .001f, .007f), grey);
            var glow = new GameObject("Leaflet glow").AddComponent<Light>();
            glow.transform.SetParent(root.transform, false);
            glow.transform.localPosition = new Vector3(0f, .16f, 0f);
            glow.type = LightType.Point;
            glow.color = new Color(.35f, 1f, .6f);
            glow.range = .75f;
            glow.shadows = LightShadows.None;
            game.StartCoroutine(Breathe(glow));
            Physics.SyncTransforms();
            return placed.Concat(new[] { pickup }).ToArray();
        }

        static System.Collections.IEnumerator Breathe(Light glow)
        {
            while (glow != null)
            {
                glow.intensity = .28f + .2f * Mathf.Sin(Time.time * 2.6f);
                yield return null;
            }
        }

        static void Part(Transform parent, Vector3 at, Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var solid = part.GetComponent<Collider>();
            solid.enabled = false;
            Object.Destroy(solid);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = at;
            part.transform.localScale = scale;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
