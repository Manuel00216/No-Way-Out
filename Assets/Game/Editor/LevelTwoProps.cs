using System;
using System.Linq;
using TMPro;
using UnityEngine;
using static HollowHalls.Editor.GameplayProps;

namespace HollowHalls.Editor
{
    public static partial class LevelTwoInstaller
    {
        internal static CodeLockInteractable BuildKeypad(string name, Vector3 p, Quaternion rotation, Transform parent = null)
        {
            var body = Box(name, p, new Vector3(.28f, .38f, .10f), metal, parent);
            body.transform.rotation = rotation;
            var display = Box("Four-digit display", p + rotation * new Vector3(0, .11f, -.065f), new Vector3(.20f, .07f, .025f), dark, body.transform, false);
            display.transform.rotation = rotation;
            Label(body.transform, "----", p + rotation * new Vector3(0, .11f, -.082f), rotation, .4f, .18f, .06f);
            for (int i = 0; i < 10; i++)
            {
                var local = i == 9 ? new Vector3(0, -.14f, -.065f) : new Vector3(-.08f + i % 3 * .08f, .025f - i / 3 * .06f, -.065f);
                var button = Box("Raised keypad button " + ((i + 1) % 10), p + rotation * local, new Vector3(.055f, .045f, .025f), brass, body.transform, false);
                button.transform.rotation = rotation;
                Label(body.transform, ((i + 1) % 10).ToString(), p + rotation * (local + Vector3.back * .017f), rotation, .26f, .05f, .04f);
            }
            return body.AddComponent<CodeLockInteractable>();
        }
        static CodeLockInteractable BuildVault(Vector3 p)
        {
            var vault = Group("Finance code vault", p).transform;
            var paint = Material("VaultPaint", new Color(.23f, .29f, .33f), "Level2");
            Box("Vault back", p + new Vector3(0, .57f, -.31f), new Vector3(1f, 1.14f, .07f), paint, vault);
            foreach (float x in new[] { -.47f, .47f })
                Box("Vault side", p + new Vector3(x, .57f, 0), new Vector3(.07f, 1.14f, .65f), paint, vault);
            Box("Vault floor", p + new Vector3(0, .06f, 0), new Vector3(1, .12f, .65f), paint, vault);
            Box("Vault roof", p + new Vector3(0, 1.1f, 0), new Vector3(1, .08f, .65f), paint, vault);
            Box("Vault interior shelf", p + new Vector3(0, .53f, -.015f), new Vector3(.87f, .035f, .58f), metal, vault);
            foreach (float x in new[] { -.4f, .4f })
                foreach (float z in new[] { -.24f, .24f }) Box("Vault foot", p + new Vector3(x, -.015f, z), new Vector3(.12f, .06f, .12f), dark, vault);
            var hinge = Group("Finance vault door hinge", p + new Vector3(.46f, .04f, .35f), vault).transform;
            var doorLeaf = Box("Finance vault thick door", p + new Vector3(0, .57f, .35f), new Vector3(.92f, 1.06f, .09f), paint, hinge);
            foreach (float y in new[] { .22f, .91f })
            {
                Cylinder("Vault hinge barrel", p + new Vector3(.48f, y, .36f), .07f, .16f, metal, hinge);
                Cylinder("Vault locking bolt", p + new Vector3(-.40f, y, .27f), .05f, .13f, metal, hinge, Quaternion.Euler(0, 0, 90));
            }
            var handle = Cylinder("Vault turn handle hub", p + new Vector3(0, .35f, .43f), .11f, .04f, brass, hinge, Quaternion.Euler(90, 0, 0));
            for (int i = 0; i < 3; i++)
            {
                float angle = i * 120 * Mathf.Deg2Rad;
                var spoke = Box("Vault turn handle spoke", p + new Vector3(Mathf.Sin(angle) * .08f, .35f + Mathf.Cos(angle) * .08f, .46f),
                    new Vector3(.035f, .16f, .035f), metal, hinge, false);
                spoke.transform.rotation = Quaternion.Euler(0, 0, -i * 120);
            }
            foreach (float x in new[] { -.39f, .39f })
                foreach (float y in new[] { .12f, 1.02f })
                    Cylinder("Vault door rivet", p + new Vector3(x, y, .41f), .025f, .014f, brass, hinge, Quaternion.Euler(90, 0, 0));
            var door = hinge.gameObject.AddComponent<SwingDoorInteractable>();
            door.Configure(hinge, 105, false, null, true);
            IgnoreDoorForBake(hinge);
            var keypad = BuildKeypad("Finance vault keypad", p + new Vector3(-.02f, .79f, .43f), Quaternion.Euler(0, 180, 0), hinge);
            Note("Finance exit instruction scroll", "l2.exit_scroll", p + new Vector3(0, .58f, -.02f),
                "Registrar on the ground floor holds the EXIT RECORD SHEET. Sort its RECORD NUMBERS from smallest to largest, " +
                "keeping the digit attached to each record. Enter those four digits at the ground-floor side exit.");
            var scroll = root.GetComponentsInChildren<PickupInteractable>(true).Single(item => item.ItemId == "l2.exit_scroll");
            scroll.transform.SetParent(vault, true);
            keypad.Configure("4320", "Finance vault keypad", scroll.gameObject, false, door);
            scroll.gameObject.SetActive(false);
            Label(vault, "FINANCE RECORDS", p + new Vector3(0, 1.35f, .37f), Quaternion.Euler(0, 180, 0), .85f, 1.4f, .2f);
            return keypad;
        }
        static Vector3 UpperPoint(string room, float inset = 1.3f)
        {
            var label = UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).First(t => t.name == room);
            var head = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
                .Where(r => r.name == room + " door head" && r.bounds.center.y > 5.8f && r.bounds.center.y < 6)
                .OrderBy(r => Vector3.Distance(r.bounds.center, label.transform.position)).First();
            var outside = label.transform.position - head.bounds.center; outside.y = 0;
            var point = head.bounds.center - outside.normalized * inset; point.y = Floor + .08f;
            return point;
        }
        static void Battery(Vector3 p, string id)
        {
            var parent = Pickup("Spare battery", id, p, "Spare battery found. When the flashlight is empty, press F to use a battery.").transform;
            Cylinder("Battery casing", p, .065f, .17f, dark, parent);
            Cylinder("Battery terminal", p + Vector3.up * .09f, .026f, .015f, brass, parent);
        }
        static void HideUnderDesk(string name, Vector3 p)
        {
            Desk(name, p + Vector3.up * .74f);
            var desk = root.Find(name);
            var hidden = Group(name + " hide point", p + Vector3.up * .02f, desk).transform;
            Physics.SyncTransforms();
            var offsets = new[] { new Vector3(0, .06f, -1.1f), new Vector3(-1.2f, .06f, 0), new Vector3(1.2f, .06f, 0), new Vector3(0, .06f, 1.1f) };
            var offset = offsets.FirstOrDefault(o => !Physics.CheckCapsule(p + o + Vector3.up * .3f, p + o + Vector3.up * 1.5f,
                .28f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                Physics.Raycast(p + o + Vector3.up * .4f, Vector3.down, 1, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore));
            if (offset == Vector3.zero) throw new InvalidOperationException("No clear hiding exit for " + name);
            var leave = Group(name + " clear exit", p + offset, desk).transform;
            desk.gameObject.AddComponent<HidingSpotInteractable>().Configure(hidden, false, leave);
            Label(desk, "[E] HIDE", p + new Vector3(0, .81f, -.25f), Quaternion.Euler(90, 0, 0), .4f, .5f, .15f);
        }
        static void SupportingRoomCoverage()
        {
            Desk("Front Room 102 notice desk", new Vector3(27.6f, .74f, 3.2f));
            Note("Front Room 102 directions", "l2.front102_note", new Vector3(27.6f, .82f, 3.2f), "This is FRONT Room 102. Dean's spare key is in REAR Room 102, near Admission, on the ground floor.");
            Desk("Admission visitor desk", new Vector3(14.5f, .74f, 34.9f));
            Note("Admission directions", "l2.admission_note", new Vector3(14.5f, .82f, 34.9f), "Rear Room 102 is beside this part of the building. Its teacher's desk holds Dean's spare key. Follow Guidance's upstairs directions.");
            Note("SHS Faculty patrol notice", "l2.shs_note", new Vector3(25.7f, .845f, 18), "The upstairs patrol passes Room 201. Its closet can conceal you, but entering while watched is unsafe.");
            Desk("College Faculty notice desk", new Vector3(11.5f, .74f, 44.8f));
            Note("College Faculty records lead", "l2.college_note", new Vector3(11.5f, .82f, 44.8f), "Room 205 upstairs keeps the instructions for Finance's vault. Different records are stored on different floors.");
            Closet(null, "HRM optional hiding closet", false);
            Bandage(new Vector3(26.2f, .12f, 44.8f), "l2.hrm_bandage");
            HideUnderDesk("Guidance hiding desk", new Vector3(17.3f, 0, 9.2f));
            HideUnderDesk("Stock Room hiding desk", new Vector3(22.6f, 0, 46));
            Battery(new Vector3(29.2f, .2f, 44.5f), "l2.supply.battery.service");
            foreach (var room in UpperRooms)
            {
                Vector3 p = room == "Room 203" ? new Vector3(28.6f, Floor + .08f, 1.5f) : UpperPoint(room);
                string suffix = room.ToLowerInvariant().Replace(" ", "_").Replace("-", "_");
                var coin = Pickup("Coin - " + room, "l2.coin." + suffix, p, "Exploration token found. Each token is rewarded once.").transform;
                Cylinder("Reward coin", p, .12f, .018f, brass, coin);
                Label(coin, "N", p + Vector3.up * .012f, Quaternion.Euler(90, 0, 0), .3f, .08f, .08f);
            }
            Battery(new Vector3(28.6f, Floor + .85f, 1.5f), "l2.supply.battery.room203");
            foreach (var room in new[] { "Computer Lab 2", "Storage Room", "Janitorial", "ME" })
                Battery(UpperPoint(room, .6f) + Vector3.up * .09f, "l2.supply.battery." + room.ToLowerInvariant().Replace(" ", "_"));
            Bandage(UpperPoint("Room 206"), "l2.supply.bandage.room206");
            Bandage(UpperPoint("Fire CR"), "l2.supply.bandage.fire_cr");
            Note("Room 208 exit landmark", "l2.room208_note", UpperPoint("Room 208"), "The marked side exit is on the ground floor beside Registrar's curved stair. Finance's scroll and Registrar's records explain its lock.");
            Note("Physical Laboratory calculation hint", "l2.physics_note", UpperPoint("Room 209 - Physical Laboratory"), "Appending a zero comes after multiplication. Find the two named records; this laboratory is not ground-floor Computer Lab 1.");
            Note("High Sage Lab Finance directions", "l2.highsage_note", UpperPoint("High Sage Lab"), "Finance Office is upstairs, near the rear of the central landing. Room 205 keeps its vault instructions.");
            Note("Student Affairs key reminder", "l2.student_affairs_note", UpperPoint("Student Affairs Office"), "Dean's spare office key belongs to rear Room 102 downstairs. The separate second-floor key controls the stair barriers.");
            HideUnderDesk("Conference Room hiding desk", new Vector3(16, Floor, .9f));
            Note("Conference Room records lead", "l2.conference_note", new Vector3(16, Floor + .82f, .9f), "Room 205 keeps the vault instructions. You can shelter in Room 201 before searching for them.");
            Closet(new Vector3(32.3f, Floor, 18.3f), "Children Theater optional hiding closet", false);
            Closet(new Vector3(32.5f, Floor, 26.7f), "Fire CR optional hiding closet", false);
            // No hiding desk at the janitorial stair: it stood in the one-desk-wide path to the gate and blocked the climb.
            // Keep floor rewards out from under the new mandatory desks and closet sides.
            foreach (var pickup in root.GetComponentsInChildren<PickupInteractable>(true))
            {
                if (pickup.ItemId == "l2.coin.dean") pickup.transform.position += Vector3.back * 1.2f;
                if (pickup.ItemId == "l2.coin.admin") pickup.transform.position = new Vector3(25.3f, .85f, 12.45f);
                if (pickup.ItemId == "l2.coin.shs") pickup.transform.position = new Vector3(25.25f, .85f, 17.9f);
                if (pickup.ItemId == "l2.supply.battery.service") pickup.transform.position = new Vector3(27.5f, .2f, 42.7f);
                if (pickup.ItemId == "l2.coin.janitorial") pickup.transform.position = new Vector3(38.7f, Floor + .085f, 20.1f);
                if (pickup.ItemId == "l2.coin.room_205") pickup.transform.position += Vector3.left * .8f;
                if (pickup.ItemId == "l2.coin.fire_cr") pickup.transform.position += Vector3.left * .6f;
                if (pickup.ItemId == "l2.supply.bandage.fire_cr") pickup.transform.position += new Vector3(-.6f, 0, -.3f);
            }
        }
    }
}
