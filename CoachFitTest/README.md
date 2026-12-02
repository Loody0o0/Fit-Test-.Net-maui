# Coach Fit Test (.NET MAUI – Android phone + Windows PC)

An app for a coach to run a **monthly 1-minute fitness test** for students:
Pull-ups, Push-ups, Sit-ups, Burpees and Squats (you can add or delete tests).

## What the app does

**Results tab** (main screen)
- Pick the month with ◀ ▶ (tap the month name to jump back to this month).
- **📅 Test date:** the exact day of the test. It is saved automatically with the first score
  (today's date). Tap the date to change it.
- **💾 Last saved:** the exact date and time a score in this table was last saved.
- Students are listed A to Z. Each test is a column.
- Tap any box to type a score. **Save & Next** jumps to the next student, so you can enter a whole class fast.
- The **Average** row shows the average of every test.
- Colors:
  - 🟩 **green** = above the average
  - 🟨 **yellow** = average, or up to 15% below it
  - 🟥 **red** = 15% or more below the average
- **Ring rows:** if a student can't do pull-ups, switch on "Did ring rows (RR)" when typing the score.
  The number is saved in the Pull-ups column with **RR** beside it (for example `12 RR`).
  RR scores are **not colored** and are **not counted** in the pull-up average.
  Next month the app remembers who did RR.
- **🏆 Top score (all time):** the best score ever in each test and the student who did it.
  It stays until someone does **more** (a tie does not replace it), even in later months and even if
  that student is deleted. Ring rows don't count. The top-score box in the table has a **gold border**;
  tap the 🏆 row to see the exact date. If you fix a wrong score, the top score is worked out again.
- **Total** (orange column at the right end of the table): all tests added up for each student.
  Ring rows count **half, rounded down** (30 RR = 15, 31 RR = 15). Tap a total to see how it was added up.
  The 🏆 row shows the **all-time top total** (best monthly total ever, kept until someone beats it).
- **🏅 Leaderboard** (below the table): students sorted by total, highest first, with 🥇🥈🥉.
  Equal totals share a place. A student who missed a test shows "4 of 5 tests".
- **📤 Share:** send the table to WhatsApp (or any app) as
  - a **picture** of the colored table (best for WhatsApp groups),
  - a **text message** with 🟢🟡🔴 dots, or
  - an **Excel file (CSV)**.

**Saved tab** – at the top, a **🏆 All-time top scores** card (each test, the score, who did it and when).
Below it, every monthly table, newest first, with its exact test date, last-saved time and
how many students were tested. Tap **Open** to see or edit it, or **Share** to send it.
Tables are saved on the phone automatically and kept.

**🔄 Phone ⇄ PC (Saved tab)** – move results between devices without typing them again:
- Share → **📲 Send to another device** sends one month; **📤 Send all months** sends everything.
  This makes a small `.fittest` file (phone: send it with WhatsApp, email, Bluetooth…;
  PC: it is saved in *Documents\Coach Fit Test* and the folder opens).
- On the other phone or PC: **Saved tab → 📥 Receive from another device** → choose the `.fittest` file.
  Missing students and tests are added automatically, then the tables, dates and top scores.
  If a score is different on the two devices, the app asks which one to keep.

**Students tab** – add, rename and delete students. The list is always sorted A to Z.
You can add many at once: `Ahmed, Omar, Sara`.

**Tests tab** – add, rename and delete tests. Switch on "Ring rows (RR) option" for any test where RR is allowed
(it is on for Pull-ups). "Restore default tests" brings back the 5 default tests.

**Timer tab** – 1 minute by default. Use − / + to set 1 to 60 minutes (the app remembers it).
Start / Pause / Reset, beeps at 3-2-1, a long beep and vibration when time is up, and the screen stays on while it runs.

---

## The Windows PC version

The same app also runs on Windows 10 and 11 PCs. The GitHub build makes:
- **CoachFitTest-Setup.exe** – a normal installer (Next → Install). It adds the app to the Start menu
  and (if you tick it) the desktop, and it can be removed in *Settings → Apps* like any other app.
  No administrator password and no .NET install needed.
- **CoachFitTest-Windows-Portable.zip** – unzip anywhere and run `CoachFitTest.exe` (no install).

On the PC, Share saves files in *Documents\Coach Fit Test* and opens that folder,
and "Text message" copies the text so you can paste it (Ctrl + V) in WhatsApp.

### Giving the app to other people
The Releases page of a **Private** repository can only be opened by you. To give the app to someone:
download `CoachFitTest-Setup.exe` (PC) or `CoachFitTest.apk` (phone) and send it to them,
or put it on Google Drive and share the link ("Anyone with the link").

Because the installer is not signed with a paid certificate, Windows may show
**"Windows protected your PC"** the first time. Click **More info → Run anyway**.
(To remove that warning for everyone, the app can be published on the Microsoft Store,
which is free for individual developers, or the Setup.exe can be signed with a code-signing certificate.)

## Step 1 – Build the APK and Setup.exe on GitHub (needs a computer)

GitHub builds the APK for you for free in the cloud. Uploading the project folder needs a computer
(a phone browser can't upload folders). Everything after that works on your phone.

1. Make a free account at **github.com** and sign in.
2. Click **+** (top right) → **New repository**. Give it a name (for example `coach-fit-test`),
   choose **Private**, and click **Create repository**.
3. On the new repository page click **"uploading an existing file"**.
4. Unzip `CoachFitTest.zip`. Open the unzipped `CoachFitTest` folder and **drag everything inside it**
   into the GitHub page: the `.github` folder, the `CoachFitTest` folder, `CoachFitTest.sln`,
   `README.md`, `.gitignore`. (On a Mac, press **Cmd + Shift + .** in Finder to see the hidden `.github` folder.)
5. Click **Commit changes**.
6. Open the **Actions** tab. **Build Android APK and Windows app** starts by itself and takes about 15–25 minutes.
   Wait for the green ✓.

If the build shows a red ✗, open it, click the red step, copy the error text, and send it to Claude to fix.

If the `.github` folder did not upload: on GitHub click **Add file → Create new file**, type the name
`.github/workflows/build-apk.yml`, paste the content of that file from the zip, and click **Commit changes**.

## Step 2 – Download and install on your phone

1. On your Android phone open **Chrome** and go to **github.com**. Sign in.
2. Open your repository (tap your picture → **Your repositories** → `coach-fit-test`).
3. Scroll down to **Releases** and tap the newest one (**Coach Fit Test 1.x**).
   (Or type `github.com/YOUR-NAME/coach-fit-test/releases` in Chrome.)
4. Tap **CoachFitTest.apk** to download it.
5. When the download finishes, tap **Open** (or open the **Files / Downloads** app and tap the APK).
6. Android asks to allow installs from Chrome: tap **Settings** → turn on **Allow from this source** → go back → **Install**.
7. If **Google Play Protect** shows a warning (it does this for apps not from the Play Store),
   tap **More details** → **Install anyway**.
8. Open **Coach Fit Test** from your home screen.

### Updating the app later
Upload the changed files to the same repository (same steps as above; GitHub replaces the old files).
A new build starts by itself, gets a higher version number, and appears in **Releases**.
Install the new APK over the old one – your students, scores and dates stay,
because every APK is signed with the same key (`coachfittest.keystore`).

**Keep the repository Private** – the signing key and its password are inside the project.
If you ever want to publish on Google Play, make a new private key first.

---

## Build on your own PC instead (optional)

Needs Visual Studio 2022/2026 with the **.NET Multi-platform App UI** workload (Windows), or the .NET 10 SDK:

```
dotnet workload install maui-android
dotnet publish CoachFitTest/CoachFitTest.csproj -f net10.0-android -c Release
```

The APK is in `CoachFitTest/bin/Release/net10.0-android/publish/`.
In Visual Studio you can also open `CoachFitTest.sln`, plug in your Android phone (USB debugging on) and press Run.
