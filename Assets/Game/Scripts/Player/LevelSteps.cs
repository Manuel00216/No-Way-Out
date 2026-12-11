using System.Collections.Generic;

namespace HollowHalls
{
    // The on-screen to-do list: a short title and a few steps for the current task only.
    // Steps say what to do and where, never the answer. Keep them in step with each level's TaskIndex.
    public sealed partial class LevelOneGame
    {
        List<(string text, bool done)> steps;

        // Fills the list and returns the task's title, or null when there is nothing to show.
        public string CurrentSteps(List<(string text, bool done)> list)
        {
            list.Clear();
            if (!ready || player == null) return null;
            steps = list;
            int task = TaskIndex;
            if (task == 0 && !Has("room101_exited"))
            {
                Step("Find Room 101's key", "Hanapin ang susi ng Room 101", Has("room101_key"));
                Step("Leave the classroom", "Lumabas ng silid-aralan", Has("room101_exited"));
                return T("Escape the classroom", "Tumakas sa silid-aralan");
            }
            switch (levelNumber)
            {
                case 1: return EasySteps(task);
                case 2: return MediumSteps(task);
                case 3: return HardSteps(task);
                case 4: return ExtremeSteps(task);
                default: return NightmareSteps(task);
            }
        }

        static string T(string english, string tagalog) => HudKit.T(english, tagalog);
        bool Has(string suffix) => HasEvent(Id(suffix));
        void Step(string english, string tagalog, bool done) => steps.Add((T(english, tagalog), done));
        float Height => player.transform.position.y;
        bool CodeAccepted => exitKeypad.IsUnlocked;

        string EasySteps(int task)
        {
            switch (task)
            {
                case 1:
                    Step("Read Guidance's note", "Basahin ang tala sa Guidance", Has("guidance_note"));
                    Step("Take Administration's key in front Room 102", "Kunin ang susi ng Administration sa harapang Room 102", Has("administration_key"));
                    return T("Find a way in", "Humanap ng daan papasok");
                case 2:
                    Step("Hide in the HRM mock hotel closet", "Magtago sa aparador ng HRM mock hotel", inIntroCloset);
                    Step("Wait for the footsteps to fade, then leave", "Hintaying mawala ang yabag, saka lumabas", Has("intro_hide_complete"));
                    return T("Learn to hide", "Matutong magtago");
                case 3:
                    Step("Read Admission's message", "Basahin ang mensahe sa Admission", Has("admission_note"));
                    Step("Unlock the Administration Office", "Buksan ang Administration Office", Has("administration_unlocked"));
                    Step("Take Registrar's spare key", "Kunin ang ekstrang susi ng Registrar", Has("registrar_key"));
                    return T("Get into the offices", "Pasukin ang mga opisina");
                case 4:
                    Step("Unlock the Registrar", "Buksan ang Registrar", Has("registrar_unlocked"));
                    Step("Read the exit scroll", "Basahin ang kasulatan ng labasan", Has("exit_scroll"));
                    Step("Find the symbol chart in Computer Lab 1", "Hanapin ang tsart ng simbolo sa Computer Lab 1", Has("symbol_chart"));
                    return T("Gather the exit clues", "Tipunin ang mga clue ng labasan");
                case 5:
                    Step("Solve the symbol order (J shows your clues)", "Lutasin ang ayos ng simbolo (J para sa mga clue)", CodeAccepted);
                    Step("Enter it at the stair gate across from Admission", "Ilagay sa tarangkahan ng hagdan sa tapat ng Admission", CodeAccepted);
                    Step("Climb to the second floor", "Umakyat sa second floor", false);
                    return T("Escape upstairs", "Tumakas paakyat");
                default: return null;
            }
        }

        string MediumSteps(int task)
        {
            switch (task)
            {
                case 1:
                    Step("Read Guidance's note", "Basahin ang tala sa Guidance", Has("guidance_note"));
                    Step("Take Dean's key from rear Room 102", "Kunin ang susi ng Dean sa likurang Room 102", Has("deans_office_key"));
                    Step("Take the second-floor key in Dean's Office", "Kunin ang susi ng second floor sa Dean's Office", Has("second_floor_key"));
                    Step("Go up the open stair across from Admission", "Umakyat sa bukas na hagdan sa tapat ng Admission", Has("second_floor_entered"));
                    return T("Get upstairs", "Umakyat sa itaas");
                case 2:
                    Step("Hide in Room 201, then leave safely", "Magtago sa Room 201, saka lumabas nang ligtas", Has("upstairs_hide_complete"));
                    Step("Unlock Room 205 with your key", "Buksan ang Room 205 gamit ang susi", ClueRoomOpened || Has("vault_scroll"));
                    Step("Take the vault scroll", "Kunin ang kasulatan ng vault", Has("vault_scroll"));
                    return T("Search upstairs", "Maghanap sa itaas");
                case 3:
                    Step("Go back to the ground floor", "Bumalik sa ground floor", Height < 1.5f);
                    Step("Read the record in Computer Lab 1", "Basahin ang rekord sa Computer Lab 1", Has("lab_factor"));
                    Step("Use the camera monitor in Computer Lab 2", "Gamitin ang camera monitor sa Computer Lab 2", Has("cctv_seen") || Has("library_factor"));
                    return T("Find the first number", "Hanapin ang unang numero");
                case 4:
                    Step("Go upstairs again", "Umakyat ulit", Height > 3f);
                    Step("Read the record in the Library", "Basahin ang rekord sa Library", Has("library_factor"));
                    return T("Find the second number", "Hanapin ang pangalawang numero");
                case 5:
                    Step("Work out the code (J shows your clues)", "Alamin ang code (J para sa mga clue)", Has("finance_vault_opened"));
                    Step("Open the vault in Finance Office", "Buksan ang vault sa Finance Office", Has("finance_vault_opened"));
                    Step("Take the exit scroll", "Kunin ang kasulatan ng labasan", Has("exit_scroll"));
                    return T("Open the vault", "Buksan ang vault");
                case 6:
                    Step("Go back to the ground floor", "Bumalik sa ground floor", Height < 1.5f);
                    Step("Take the record sheet in Registrar", "Kunin ang listahan ng rekord sa Registrar", Has("exit_records"));
                    return T("Find the exit records", "Hanapin ang mga rekord ng labasan");
                case 7:
                    Step("Sort the records (J shows your clues)", "Ayusin ang mga rekord (J para sa mga clue)", CodeAccepted);
                    Step("Enter the code at the janitorial stair upstairs", "Ilagay ang code sa hagdan ng janitorial sa itaas", CodeAccepted);
                    Step("Climb to the third floor", "Umakyat sa third floor", false);
                    return T("Escape to the third floor", "Tumakas sa third floor");
                default: return null;
            }
        }

        string HardSteps(int task)
        {
            switch (task)
            {
                case 1:
                    Step("Read Guidance's note", "Basahin ang tala sa Guidance", Has("guidance_note"));
                    Step("Take the second-floor key in Admission Office", "Kunin ang susi ng second floor sa Admission Office", Has("second_floor_key"));
                    Step("Go up the open stair across from Admission", "Umakyat sa bukas na hagdan sa tapat ng Admission", Has("second_floor_entered"));
                    return T("Get upstairs", "Umakyat sa itaas");
                case 2:
                    Step("Hide in Room 201, then leave safely", "Magtago sa Room 201, saka lumabas nang ligtas", Has("upstairs_hide_complete"));
                    Step("Unlock High Sage Lab with your key", "Buksan ang High Sage Lab gamit ang susi", ClueRoomOpened || Has("vault_scroll"));
                    Step("Take the vault scroll", "Kunin ang kasulatan ng vault", Has("vault_scroll"));
                    return T("Search upstairs", "Maghanap sa itaas");
                case 3:
                    Step("Read the record in Computer Lab 1", "Basahin ang rekord sa Computer Lab 1", Has("lab_record"));
                    Step("Open the vault in Administration", "Buksan ang vault sa Administration", Has("administration_vault_opened"));
                    Step("Take the rope", "Kunin ang lubid", Has("rope"));
                    Step("Take the grappling hook", "Kunin ang grappling hook", Has("grappling_hook"));
                    return T("Get the climbing tools", "Kunin ang gamit sa pag-akyat");
                case 4:
                    Step("Tie the tools to the marked anchor upstairs", "Ikabit ang mga gamit sa markadong angkla sa itaas", ThirdFloorUnlocked);
                    Step("Walk up to the third floor", "Umakyat sa third floor", Has("third_floor_entered"));
                    return T("Reach the third floor", "Marating ang third floor");
                case 5:
                    Step("Find Dean's Office key in Room 301", "Hanapin ang susi ng Dean's Office sa Room 301", Has("deans_office_key"));
                    Step("Read the note in AVR 1", "Basahin ang tala sa AVR 1", Has("avr_note"));
                    return T("Search the third floor", "Maghanap sa third floor");
                case 6:
                    Step("Go down to the second floor", "Bumaba sa second floor", Height < 6f);
                    Step("Take Room 304's key in the Library", "Kunin ang susi ng Room 304 sa Library", Has("room304_key"));
                    return T("Find a spare key", "Hanapin ang ekstrang susi");
                case 7:
                    Step("Unlock Room 304 on the third floor", "Buksan ang Room 304 sa third floor", Has("room304_unlocked"));
                    Step("Take the exit scroll", "Kunin ang kasulatan ng labasan", Has("exit_scroll"));
                    return T("Open Room 304", "Buksan ang Room 304");
                case 8:
                    Step("Unlock Dean's Office on the ground floor", "Buksan ang Dean's Office sa ground floor", Has("deans_office_unlocked"));
                    Step("Read the colour record", "Basahin ang rekord ng kulay", Has("deans_records"));
                    Step("Read the exit directions in Registrar", "Basahin ang direksiyon ng labasan sa Registrar", Has("exit_directions"));
                    return T("Finish the investigation", "Tapusin ang imbestigasyon");
                case 9:
                    Step("Combine your clues (press J)", "Pagsamahin ang mga clue (pindutin ang J)", CodeAccepted);
                    Step("Enter the code at the basement gate across from Admission", "Ilagay ang code sa tarangkahan ng basement sa tapat ng Admission", CodeAccepted);
                    Step("Go down the stairs", "Bumaba sa hagdan", false);
                    return T("Escape through the basement", "Tumakas sa basement");
                default: return null;
            }
        }

        string ExtremeSteps(int task)
        {
            switch (task)
            {
                case 0:
                    Step("Read Guidance's note", "Basahin ang tala sa Guidance", Has("guidance_note"));
                    Step("Find Dean's key in rear Room 102", "Hanapin ang susi ng Dean sa likurang Room 102", Has("deans_office_key"));
                    Step("Unlock Dean's Office", "Buksan ang Dean's Office", Has("deans_office_unlocked"));
                    Step("Take the second-floor key", "Kunin ang susi ng second floor", Has("second_floor_key"));
                    return T("Get the second-floor key", "Kunin ang susi ng second floor");
                case 1:
                    Step("Unlock the Library upstairs", "Buksan ang Library sa itaas", ClueRoomOpened || Has("library_route_note"));
                    Step("Read the route directions", "Basahin ang direksiyon ng ruta", Has("library_route_note"));
                    Step("Find the third-floor key in Room 208", "Hanapin ang susi ng third floor sa Room 208", Has("third_floor_key"));
                    return T("Find the third-floor key", "Hanapin ang susi ng third floor");
                case 2:
                    Step("Take Stock Room's key in Administration", "Kunin ang susi ng Stock Room sa Administration", Has("stock_room_key"));
                    Step("Unlock the Stock Room", "Buksan ang Stock Room", Has("stock_room_unlocked"));
                    Step("Take the underground key", "Kunin ang susi ng underground", Has("underground_key"));
                    return T("Get underground access", "Kunin ang daan sa underground");
                case 3:
                    Step("Unlock a third-floor stair", "Buksan ang hagdan sa third floor", ThirdFloorUnlocked);
                    Step("Go up", "Umakyat", Has("third_floor_entered"));
                    Step("Search Room 301", "Halughugin ang Room 301", Has("parking_search_note"));
                    return T("Search the third floor", "Maghanap sa third floor");
                case 4:
                    Step("Unlock the underground stair near Admission", "Buksan ang hagdan sa underground malapit sa Admission", UndergroundUnlocked);
                    Step("Go down to the parking", "Bumaba sa parking", Has("underground_entered"));
                    Step("Search the rear parking container", "Halughugin ang container sa likod ng parking", Has("vault_scroll"));
                    Step("Find the boarded ramp exit", "Hanapin ang napakuang labasan sa rampa", Has("underground_exit_discovered"));
                    return T("Search the parking", "Maghanap sa parking");
                case 5:
                    Step("Read the station order in the Library", "Basahin ang ayos ng istasyon sa Library", Has("station_order"));
                    Step("Open the vault in Finance Office", "Buksan ang vault sa Finance Office", Has("finance_vault_opened"));
                    Step("Take the crowbar", "Kunin ang crowbar", Has("crowbar"));
                    return T("Get the crowbar", "Kunin ang crowbar");
                case 6:
                    Step("Go to the ground floor", "Pumunta sa ground floor", Height < 1.5f && Height > -1f);
                    Step("Read the maintenance note in Registrar", "Basahin ang tala ng maintenance sa Registrar", Has("maintenance_note"));
                    return T("Which room is boarded?", "Aling silid ang napakuan?");
                case 7:
                    Step("Pry the boards off Room 303", "Tanggalin ang mga tabla sa Room 303", Has("room303_boards_removed"));
                    Step("Take the exit scroll", "Kunin ang kasulatan ng labasan", Has("exit_scroll"));
                    return T("Open Room 303", "Buksan ang Room 303");
                case 8:
                    Step("Go to the second floor", "Pumunta sa second floor", Height > 3f && Height < 6f);
                    Step("Read the priority record in the Library", "Basahin ang rekord ng priority sa Library", Has("library_priorities"));
                    return T("First priority record", "Unang rekord ng priority");
                case 9:
                    Step("Go to the ground floor", "Pumunta sa ground floor", Height < 1.5f && Height > -1f);
                    Step("Read the record in Computer Lab 1", "Basahin ang rekord sa Computer Lab 1", Has("lab_priorities"));
                    return T("Second priority record", "Pangalawang rekord ng priority");
                case 10:
                    Step("Go underground", "Pumunta sa underground", Height < -1.5f);
                    Step("Use the crowbar on the exit boards", "Gamitin ang crowbar sa mga tabla ng labasan", Has("underground_exit_boards_removed"));
                    return T("Clear the exit", "Linisin ang labasan");
                case 11:
                    Step("Work out the code (J shows your clues)", "Alamin ang code (J para sa mga clue)", CodeAccepted);
                    Step("Enter it at the exit keypad", "Ilagay sa keypad ng labasan", CodeAccepted);
                    Step("Walk out up the ramp", "Lumabas paakyat sa rampa", false);
                    return T("Escape", "Tumakas");
                default: return null;
            }
        }

        // Nightmare gives shorter directions on purpose.
        string NightmareSteps(int task)
        {
            switch (task)
            {
                case 1:
                    Step("Guidance's note", "Tala sa Guidance", Has("guidance_note"));
                    Step("Dean's key (rear Room 102)", "Susi ng Dean (likurang Room 102)", Has("deans_office_key"));
                    Step("Second-floor key (Dean's Office)", "Susi ng second floor (Dean's Office)", Has("second_floor_key"));
                    Step("Underground key (Administration, then Stock Room)", "Susi ng underground (Administration, saka Stock Room)", Has("underground_key"));
                    return T("Collect the keys", "Tipunin ang mga susi");
                case 2:
                    Step("Unlock the Library upstairs", "Buksan ang Library sa itaas", ClueRoomOpened || Has("library_route_note"));
                    Step("Route note", "Tala ng ruta", Has("library_route_note"));
                    Step("Third-floor key (Room 208)", "Susi ng third floor (Room 208)", Has("third_floor_key"));
                    Step("Adjustment note (Room 205)", "Tala ng adjustment (Room 205)", Has("adjustment_note"));
                    return T("Search upstairs", "Maghanap sa itaas");
                case 3:
                    Step("Go underground", "Pumunta sa underground", Has("underground_entered"));
                    Step("Open the rear chest", "Buksan ang baul sa likod", Has("parking_container_opened"));
                    Step("Take the vault formula", "Kunin ang formula ng vault", Has("vault_scroll"));
                    return T("Search the parking", "Maghanap sa parking");
                case 4:
                    Step("Factors in Computer Lab 1", "Mga factor sa Computer Lab 1", Has("lab_factors"));
                    Step("Open Finance's vault", "Buksan ang vault ng Finance", Has("finance_vault_opened"));
                    Step("Take BOTH tools and your car key", "Kunin ang DALAWANG gamit at ang susi ng kotse", Has("crowbar") && Has("bolt_cutters") && Has("car_key"));
                    return T("Get the tools", "Kunin ang mga gamit");
                case 5:
                    Step("Maintenance note in College Faculty", "Tala ng maintenance sa College Faculty", Has("bell_note"));
                    return T("Find the bell", "Hanapin ang kampana");
                case 6:
                    Step("Go to the third floor", "Pumunta sa third floor", Has("third_floor_entered"));
                    Step("Pry open Room 303", "Puwersahing buksan ang Room 303", Has("room303_boards_removed"));
                    Step("Switch the bell OFF", "Patayin ang kampana", Has("bell_disabled"));
                    Step("Take the gym directions", "Kunin ang direksiyon sa gym", Has("gym_note"));
                    return T("Silence the bell", "Patahimikin ang kampana");
                case 7:
                    Step("Circuit order in the Library", "Ayos ng circuit sa Library", Has("circuit_order"));
                    return T("Learn the circuit", "Alamin ang circuit");
                case 8:
                    Step("Final scroll in Room 305", "Huling kasulatan sa Room 305", Has("final_scroll"));
                    return T("Take the final puzzle", "Kunin ang huling palaisipan");
                case 9:
                    Step("Exit instructions in Registrar", "Tagubilin ng labasan sa Registrar", Has("exit_instructions"));
                    return T("How to get out", "Paano makalabas");
                case 10:
                    Step("Remove the gym's boards", "Tanggalin ang mga tabla ng gym", Has("gym_boards_removed"));
                    Step("Cut the chains", "Putulin ang mga kadena", Has("gym_chains_cut"));
                    Step("Go inside", "Pumasok", Has("gym_entered"));
                    return T("Break into the gym", "Pasukin ang gym");
                case 11:
                    Step("Check your clues first (J)", "Tingnan muna ang mga clue (J)", GymPowered);
                    Step("Pull the GYM POWER lever: 60 seconds start", "Hilahin ang GYM POWER: magsisimula ang 60 segundo", GymPowered);
                    return T("Restore the power", "Ibalik ang kuryente");
                case 12:
                    Step("Read the circuit display", "Basahin ang circuit display", FinalPuzzleSolved);
                    Step("Enter the answer at the gym terminal", "Ilagay ang sagot sa terminal ng gym", FinalPuzzleSolved);
                    return T("Gym puzzle", "Palaisipan sa gym") + "  " + UnityEngine.Mathf.CeilToInt(nightmareSeconds) + "s";
                case 13:
                    Step("Get Ferdie from the closet in the gym", "Sunduin si Ferdie sa aparador sa gym", Has("friend_joined"));
                    Step("Run underground with your car key", "Tumakbo sa underground dala ang susi ng kotse", Has("friend_joined") && Has("car_key") && Height < -1.5f);
                    Step("Enter the same answer at the powered exit", "Ilagay ang parehong sagot sa labasang may kuryente", CodeAccepted);
                    Step("Walk out up the ramp", "Lumabas paakyat sa rampa", false);
                    return Has("friend_joined") ? T("Escape together", "Tumakas kayong dalawa") : T("Rescue Ferdie", "Iligtas si Ferdie");
                default: return null;
            }
        }
    }
}
