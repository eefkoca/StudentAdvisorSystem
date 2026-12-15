"""Browser end-to-end scenarios for the Student Advisor System.

Runs against a live instance (in CI: SQL Server 2022 + seeded demo data) with Playwright/Chromium.
Every step records an expected and an actual result and saves a screenshot, so the run can be
used directly as dynamic-testing evidence.

Usage: python e2e/e2e_flow.py --base-url http://localhost:5092 --out ci-results/e2e
"""
import argparse
import json
import os
import sys
import tempfile

from playwright.sync_api import sync_playwright

PASSWORD = "Passw0rd!"


class Recorder:
    def __init__(self, out_dir):
        self.out_dir = out_dir
        self.results = []
        os.makedirs(out_dir, exist_ok=True)

    def check(self, page, case_id, title, expected, condition, actual):
        shot = f"{case_id}.png"
        page.screenshot(path=os.path.join(self.out_dir, shot), full_page=True)
        status = "PASS" if condition else "FAIL"
        self.results.append({"id": case_id, "title": title, "expected": expected,
                             "actual": actual, "status": status, "screenshot": shot})
        print(f"[{status}] {case_id} {title} -> {actual}")

    def save(self):
        with open(os.path.join(self.out_dir, "e2e-results.json"), "w", encoding="utf-8") as f:
            json.dump(self.results, f, indent=2)
        return all(r["status"] == "PASS" for r in self.results)


def flash(page):
    for cls in (".alert-success", ".alert-danger"):
        loc = page.locator(cls)
        if loc.count():
            return loc.first.inner_text().strip()
    return "(no message)"


def login(page, base, email, password=PASSWORD):
    page.goto(f"{base}/Account/Login")
    page.fill("#Email", email)
    page.fill("#Password", password)
    page.click("button[type=submit]")
    page.wait_for_load_state("networkidle")


def logout(page):
    page.click("text=Log out")
    page.wait_for_load_state("networkidle")


def run_scenarios(page, base, rec, pdf, exe):

    # E2E-01 invalid login
    login(page, base, "efe.koca@sas.edu", "wrong-password")
    msg = page.locator(".text-danger").first.inner_text().strip()
    rec.check(page, "E2E-01", "Login with a wrong password", "Error 'Invalid e-mail or password.' and user stays on the login page",
              "Invalid e-mail or password." in msg and "/Account/Login" in page.url, f"message '{msg}', url {page.url.replace(base, '')}")

    # E2E-02 student login and dashboard
    login(page, base, "efe.koca@sas.edu")
    body = page.inner_text("main")
    rec.check(page, "E2E-02", "Student logs in and sees own group on the dashboard", "Dashboard shows 'Group A - Library App' and advisor Dr. Ayse Yilmaz",
              "Group A - Library App" in body and "Dr. Ayse Yilmaz" in body, "group and advisor shown" if "Group A" in body else body[:120])

    # E2E-03 task list filtered by group
    page.click("nav >> text=Tasks")
    page.wait_for_load_state("networkidle")
    body = page.inner_text("main")
    rec.check(page, "E2E-03", "Student task list", "Only Group A tasks are listed (no 'Project proposal' of Group B)",
              "Requirements document" in body and "Project proposal" not in body, "Group A tasks only" if "Project proposal" not in body else "Group B task visible")

    # E2E-04 rejected file type
    page.click("text=Requirements document")
    page.wait_for_load_state("networkidle")
    page.set_input_files("input[type=file]", exe)
    page.click("button:has-text('Upload')")
    page.wait_for_load_state("networkidle")
    msg = flash(page)
    rec.check(page, "E2E-04", "Upload an .exe file", "Upload rejected with a file-type message",
              "Only .pdf, .docx, .pptx and .zip" in msg, msg)

    # E2E-05 valid upload
    page.set_input_files("input[type=file]", pdf)
    page.click("button:has-text('Upload')")
    page.wait_for_load_state("networkidle")
    msg = flash(page)
    body = page.inner_text("main")
    rec.check(page, "E2E-05", "Upload a PDF deliverable", "Success message, row 'V1' with the file name, task status 'In Review'",
              "uploaded" in msg and "requirements-v1.pdf" in body and "In Review" in body, msg)

    # E2E-06 request an appointment
    page.click("nav >> text=Appointments")
    page.wait_for_load_state("networkidle")
    page.fill("input[name=topic]", "SRS feedback")
    page.click("button:has-text('Request')")
    page.wait_for_load_state("networkidle")
    msg = flash(page)
    body = page.inner_text("main")
    rec.check(page, "E2E-06", "Request a meeting in the advisor's free slot", "Success message and a 'Pending' request in the list",
              "request sent" in msg and "Pending" in body, msg)

    # E2E-07 student cannot open admin page
    page.goto(f"{base}/Admin/Users")
    page.wait_for_load_state("networkidle")
    body = page.inner_text("main")
    rec.check(page, "E2E-07", "Student opens /Admin/Users", "Access denied page",
              "Access denied" in body, page.url.replace(base, ""))
    logout(page)

    # E2E-08 advisor requests a revision
    login(page, base, "ayse.yilmaz@sas.edu")
    body = page.inner_text("main")
    dashboard_ok = "submissions to review" in body
    page.click("nav >> text=Tasks")
    page.click("text=Requirements document")
    page.wait_for_load_state("networkidle")
    page.click("button:has-text('Request revision')")
    page.wait_for_load_state("networkidle")
    msg_empty = flash(page)
    page.fill("input[name=feedback]", "Please add non-functional requirements.")
    page.click("button:has-text('Request revision')")
    page.wait_for_load_state("networkidle")
    msg = flash(page)
    body = page.inner_text("main")
    rec.check(page, "E2E-08", "Advisor requests a revision (first without, then with feedback)",
              "Without feedback: error; with feedback: 'Revision requested', task back to 'In Progress'",
              dashboard_ok and "Feedback is required" in msg_empty and "Revision requested" in msg and "In Progress" in body,
              f"'{msg_empty}' then '{msg}'")

    # E2E-09 advisor approves the appointment
    page.click("nav >> text=Appointments")
    page.wait_for_load_state("networkidle")
    page.click("button:has-text('Approve')")
    page.wait_for_load_state("networkidle")
    msg = flash(page)
    body = page.inner_text("main")
    rec.check(page, "E2E-09", "Advisor approves the meeting request", "'Appointment approved.' and status 'Approved'",
              "Appointment approved." in msg and "Approved" in body, msg)

    # E2E-10 advisor adds available hours with end before start
    page.click("nav >> text=My available hours")
    page.wait_for_load_state("networkidle")
    page.fill("#StartTime", "2030-01-10T10:00")
    page.fill("#EndTime", "2030-01-10T09:00")
    page.click("button:has-text('Add slot')")
    page.wait_for_load_state("networkidle")
    msg = flash(page)
    rec.check(page, "E2E-10", "Advisor adds a slot whose end is before its start", "Error 'The end time must be after the start time.'",
              "end time must be after" in msg, msg)
    logout(page)

    # E2E-11 student sees the feedback and the approved meeting
    login(page, base, "efe.koca@sas.edu")
    page.goto(f"{base}/Assignments")
    page.click("text=Requirements document")
    page.wait_for_load_state("networkidle")
    body = page.inner_text("main")
    ok_feedback = "Revision Requested" in body and "non-functional requirements" in body
    page.click("nav >> text=Appointments")
    page.wait_for_load_state("networkidle")
    body2 = page.inner_text("main")
    rec.check(page, "E2E-11", "Student sees the advisor's feedback and the approved meeting",
              "'Revision Requested' with feedback text; appointment 'Approved'",
              ok_feedback and "Approved" in body2, "feedback visible, meeting approved" if ok_feedback and "Approved" in body2 else "missing")
    logout(page)

    # E2E-12 admin: full group
    login(page, base, "admin@sas.edu")
    page.click("nav >> text=Groups")
    page.wait_for_load_state("networkidle")
    card = page.locator(".card", has_text="Group A - Library App")
    card.locator("button:has-text('Add student')").click()
    page.wait_for_load_state("networkidle")
    msg = flash(page)
    rec.check(page, "E2E-12", "Admin adds a 3rd student to Group A", "Error 'A group can have at most 2 students.'",
              "at most 2 students" in msg, msg)

    # E2E-13 admin creates a user
    page.click("nav >> text=Users")
    page.click("text=New user")
    page.fill("#FullName", "Deniz Kaya")
    page.fill("#Email", "deniz.kaya@sas.edu")
    page.fill("#Password", "Passw0rd!")
    page.select_option("#Role", "Student")
    page.click("button:has-text('Create')")
    page.wait_for_load_state("networkidle")
    msg = flash(page)
    rec.check(page, "E2E-13", "Admin creates a new student account", "'User Deniz Kaya was created.' and the user is listed",
              "Deniz Kaya was created" in msg and "deniz.kaya@sas.edu" in page.inner_text("main"), msg)
    logout(page)

    # E2E-14 a student without a group creates a group with a partner (SVTP-7)
    login(page, base, "elif.sahin@sas.edu")
    page.fill("input[name=groupName]", "Group C - Campus Events")
    page.select_option("select[name=partnerId]", label="Deniz Kaya")
    page.click("button:has-text('Create my group')")
    page.wait_for_load_state("networkidle")
    msg = flash(page)
    body = page.inner_text("main")
    rec.check(page, "E2E-14", "Student creates her own group with a partner", "'Your project group was created.'; dashboard lists both members",
              "group was created" in msg and "Deniz Kaya" in body and "Elif Sahin" in body, msg)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--base-url", required=True)
    ap.add_argument("--out", required=True)
    args = ap.parse_args()
    base = args.base_url.rstrip("/")
    rec = Recorder(args.out)

    pdf = os.path.join(tempfile.gettempdir(), "requirements-v1.pdf")
    with open(pdf, "wb") as f:
        f.write(b"%PDF-1.4\n% E2E test deliverable\n")
    exe = os.path.join(tempfile.gettempdir(), "tool.exe")
    with open(exe, "wb") as f:
        f.write(b"MZ")

    with sync_playwright() as p:
        browser = p.chromium.launch()
        page = browser.new_page(viewport={"width": 1280, "height": 800})
        try:
            run_scenarios(page, base, rec, pdf, exe)
        except Exception as exc:  # record the crash as a failed step with a screenshot
            rec.check(page, "E2E-ERR", "Unexpected error during the scenario", "No exception",
                      False, f"{type(exc).__name__}: {exc}"[:500])
        finally:
            browser.close()

    ok = rec.save()
    sys.exit(0 if ok else 1)


if __name__ == "__main__":
    main()
