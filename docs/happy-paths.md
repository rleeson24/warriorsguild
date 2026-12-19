# Warriors Guild happy paths

Review list of the successful journeys in the guild application, written against the current code. Each path is the route a person follows on the screen, then what the server does. Where the button and the server disagree, or the screen reports success while the data does not change, that is called out on the path it belongs to.

Actors:

- **Visitor** — not signed in.
- **Guardian** — parent account. Created by registration. Can subscribe, add warriors, and approve work.
- **Warrior** — child account, created by a signed-in guardian. Does the ranks, rings, and crosses.
- **Admin** — manages catalog content, trial invites, and price plans.
- **Stripe** — payment provider. A few paths finish only after Stripe (or its webhook) succeeds.

Roles are Guardian, Warrior, and Admin. A guardian chooses which warrior they are looking at with `POST /api/Profile/SetActiveWarrior`. Until that is set, status reads and writes use the signed-in user's own id.

---

## 1. Visit the public site

1. Visitor opens `/`.
2. The home page shows public price options from `GET /api/PriceOptions`.
3. Visitor can open `/Blog` or `/Blog/{id}` and read an entry.
4. Visitor can open Privacy.

**End state:** nothing is saved.

---

## 2. Request the free report

1. `HomeViewModel.RequestFreeReport` posts the email to `POST /api/MailingList/RequestFreeReport`.
2. The provider adds them to the mailing list if they are new, or sends the report if they are already on the list and have not received it.
3. The provider emails the free report and marks `FreeReportSent`.

**End state:** a mailing-list row exists and the report has been sent once.

**Issue:** the home views do not bind `RequestFreeReport`. Opening `/` does not show this form. The path can be completed only by calling the API.

---

## 3. Join or leave the mailing list

1. A caller posts an email to `POST /api/MailingList`. The address is stored.
2. `POST /api/MailingList/Unsubscribe` sets `Subscribed` false. Delete does the same soft unsubscribe.

**End state:** the address is stored, or marked unsubscribed.

**Issue:** no page calls these two actions. The free-report request in section 2 is the mailing-list write the home view model knows about, and that button is not on the home template.

---

## 4. Admin invites someone to the trial

1. Admin opens `/Admin`, then `/Admin/Invite`.
2. Admin enters an email. `POST /api/Product/Invite` checks the address, rejects a duplicate, emails the invite, and stores `InvitedEmailAddress`.

**End state:** that email is allowed to register as a guardian.

**Issue:** the email body always tells the person to register at `https://warriorsguildtest.azurewebsites.net/Account/Register`. The register link built from the current host is never used.

---

## 5. Invited visitor registers as a guardian

1. Visitor opens `/Account/Register`.
2. They submit username, password, name, address, and the invited email.
3. `AccountController.Register` creates the user, adds the Guardian role, signs them in, and emails a confirmation link when an email is present.
4. The browser goes to `/Manage/Subscription`.
5. They open the confirmation link (`/Account/ConfirmEmail`). The account is marked email-confirmed.

**End state:** a signed-in Guardian, on the subscription page. Password sign-in works after they open the confirmation link.

**Issue:** registration is refused unless that email is already in `InvitedEmailAddress`. The invite path in section 4 is required.

**Issue:** `SignIn.RequireConfirmedEmail` is true, so `PasswordSignIn` rejects this account until `ConfirmEmail` runs. The register action still signs them in with `SignInAsync`, which does not check that flag. They are in the app now, and a later username/password login fails until the email is confirmed.

**Issue:** a warrior created with a blank email is marked confirmed immediately and never gets a confirmation message.

---

## 6. Guardian watches the intro

1. The first time a guardian loads a page, `WarriorsActionFilter` sends them to `/Dashboard/GuardianIntro` until a `SignedCovenant` row exists for them.
2. They watch the video and choose Continue.
3. `POST /api/Guardian/confirmVideoWatched` writes a `SignedCovenant` and the browser returns to `/`.

**End state:** the intro redirect stops for that guardian.

**Issue:** the intro and the warrior covenant (section 16) are the same `SignedCovenants` table. "Watched the video" and "signed the covenant" are not separate facts.

---

## 7. Guardian subscribes

1. Guardian opens `/Manage/Subscription`.
2. The page loads plans from `GET /api/PriceOptions/ForSubscription` and the current agreement from `GET /api/Subscription/mine` when one exists.
3. They pick a plan, optional extra guardians and warriors, and a Stripe token.
4. `POST /api/Subscription` (Guardian or Admin) creates the Stripe subscription, writes a `BillingAgreement` with the next payment one period out, and writes `UserSubscription` rows for the guardian and each existing child warrior.
5. If they already have a live agreement, that Stripe subscription is cancelled and replaced, then the people on the old agreement are moved to the new one.

**End state:** an active billing agreement and the guardian is the paying party. Existing child warriors are seats on that agreement.

**Issue:** `PriceOptionManager.GetPriceOption` ignores the plan id and loads the single non-voided price option. Subscribe charges that one plan. A second non-voided plan makes this lookup fail, and the plan the guardian picked is not what is loaded.

**Issue:** `PUT /api/Subscription/{id}` accepts an agreement update and returns success without saving anything.

**Issue:** subscriber checks do not look at the agreement. `MustBeSubscriberAuthorizationHandler`, `SubscriptionFinderFilter`, and `WarriorsActionFilter` set "has an active subscription" to true for every signed-in non-admin. The lookup of `BillingAgreement` is commented out. Unpaid guardians follow the same pages and APIs as paying ones.

---

## 8. Stripe records a successful invoice

1. Stripe posts `invoice.payment_succeeded` to `POST /api/StripeWebhook`.
2. The signature is checked. If that event id is already stored, the request stops and the agreement is left as it is.
3. The matching `BillingAgreement` gets `LastPaid` set to now, and `NextPaymentDue` is moved forward one month or one year. A null invoice, or an agreement with no price option, is skipped.
4. The event is stored on `StripeWebhookMessage`.

**End state:** the agreement shows as paid through the new due date.

**Issue:** the agreement is already given a future `NextPaymentDue` when it is created. The first successful invoice adds another full period on top of that date.

**Issue:** `payment_intent.succeeded` and `payment_method.attached` are accepted and only written to the console. They do not change the agreement.

**Issue:** `customer.subscription.deleted` sets `NextPaymentDue` to now when it is still in the future. It does not set `Cancelled`. Cancelling inside the app (section 9) does both.

---

## 9. Guardian cancels

1. On `/Manage/Subscription` they confirm Unsubscribe.
2. `POST /api/Subscription/Unsubscribe` cancels the Stripe subscription and sets `Cancelled` and `NextPaymentDue` to now.

**End state:** the agreement is cancelled in Stripe and in the database.

**Issue:** because subscriber checks ignore `Cancelled` (section 7), cancelling does not lock the guardian out of ranks, rings, or crosses.

---

## 10. Guardian manages cards

1. On the profile editor, `GET /api/PaymentMethods` lists Stripe cards for their customer.
2. They add a card with `POST /api/PaymentMethods?token=...`. Stripe stores the card. A new customer id is saved on the user when they did not have one.
3. They remove an extra card. The editor calls `DELETE /api/PaymentMethods/{id}`. The server action is `[HttpDelete]` with no `{id}` on the route, and it only detaches a card when the customer has more than one.

**End state:** the new card is on the Stripe customer.

**Issue:** "Make Default" is commented out on the profile page. `StripeCustomerProvider.SetDefaultPaymentMethodAsync` throws `NotImplementedException`, so choosing a default card is not a working path.

**Issue:** Remove calls `DELETE /api/PaymentMethods/{id}`, and the action does not take the id from that URL. The click does not follow the route the server exposes (`DELETE /api/PaymentMethods` with an `id` value beside the path).

---

## 11. Guardian adds a warrior

1. Guardian opens `/Manage/ManageProfiles` or Register while signed in.
2. They submit the warrior's profile. Email can be left blank.
3. `AccountController.Register` creates the user, adds the Warrior role, links them as a child of the guardian, and adds them to the session warrior list.
4. When an email was entered, a confirmation message is sent. When it was not, the account is marked confirmed.
5. When the guardian already has a billing agreement, the new warrior is also added as a non-paying seat on it.
6. The browser returns to `/Manage/ManageProfiles`.

**End state:** the guardian has a child warrior they can select. With an active agreement, that warrior is on the subscription.

**Issue:** the warrior limit is a hard-coded 5 in both Register and `GET /api/Guardian/CanAddWarrior`. The plan's warrior count and the subscription's extra-warrior count are commented out, so a paid plan cannot raise or lower the cap.

---

## 12. Sign in, recover access, sign out

**Sign in**

1. Visitor opens `/Account/Login`.
2. They submit username and password. The login form does not post `ReturnUrl`, so a success with an empty return goes to `/`, then `/Dashboard`.
3. Dashboard scripts start the browser OIDC client (`js`). Consent is off, so the existing cookie completes the code flow and the access token lands in local storage. API calls after that send the bearer token.
4. Password sign-in requires a confirmed email. The account must not be locked out. Passwords need length 6 with an upper-case letter, a lower-case letter, a digit, and a symbol.

**Forgot password**

1. Visitor submits an email at `/Account/ForgotPassword`.
2. If that user exists and the email is confirmed, they receive a reset link.
3. They open `/Account/ResetPassword`, choose a new password, and land on the confirmation page.

**Forgot username**

1. Visitor submits an email at `/Account/ForgotUserName`.
2. The confirmed account's username is emailed.
3. They see the confirmation page.

**Sign out**

1. They open `/Account/Logout` and confirm.
2. The session is cleared, the Identity cookie is removed, and they see the logged-out page.

**End state:** the person is signed in as that user, or signed out, or has a new password / their username in email.

---

## 13. External login

The Google and Facebook buttons post to `Account/ExternalLogin`, then return to `ExternalLoginCallback`.

1. **Already linked.** `ExternalLoginSignInAsync` succeeds and the browser goes to `/`, then the dashboard. This signs in the real `ApplicationUser`.
2. **Same email, login not linked yet.** The app finds the user by email, `AddLoginAsync` stores the provider, and `SignInAsync` signs them in.

**End state:** that existing guild user is signed in.

**Issue:** a provider account with no matching guild user is shown `ExternalLoginFailure` ("You have not registered this external login yet"). `ExternalLoginConfirmation` signs out and redirects before the code that would create a user, so a brand-new Google or Facebook visitor never becomes a Guardian.

**Issue:** `ExternalController.Callback` is a different path. It signs in an IdentityServer `TestUser`, not an `ApplicationUser`. The login page does not use it while local login is enabled.

**Issue:** Manage → link an external login does not complete. `LinkLoginCallback` always redirects back with an error, and the external-logins block on the account page is commented out.

---

## 14. Guardian or warrior manages their own account

From `/Manage` the linked actions are profile, password, warriors, and subscription. Phone, two-factor, and external-login blocks on that page are commented out. `SendCode` is not implemented, so a two-factor challenge during login has nowhere to go.

1. Change password. The current password matches, the new one meets the Identity rules, the cookie is refreshed, and a password-changed email is sent.
2. Set a password when the account has none (`AddPasswordAsync`). The account page then offers change-password.
3. Open `/EditProfile` and save name, address, and profile fields through `POST /api/Profile`. The save only accepts the caller's own user id.
4. Upload an avatar with `POST /api/Profile/UploadAvatar`. The file is stored on the signed-in user even when the page was opened with someone else's profile id.

**End state:** password, profile fields, and avatar match what they saved.

**Issue:** changing the email sets `EmailConfirmed` back to false, and the confirmation email in that action is commented out. The next password login fails until some other confirmation path runs, and this screen does not send one.

---

## 15. Guardian lands on the dashboard and picks a warrior

1. After intro (and, when the subscription check is actually enforced, after subscribing), `/` goes to `/Dashboard`.
2. A guardian sees the guardian dashboard: their name, username, and subscription description from `GET /api/Guardian/summary`, plus each warrior from `GET /api/Guardian/Warriors`.
3. They pick a warrior. `POST /api/Profile/SetActiveWarrior` stores that warrior id in the session.
4. Opening `/Profile/{warriorId}` does the same when that warrior is one of the guardian's children: the profile page sets `UserIdForStatuses` and shows that warrior's progress. The page itself is not behind `[Authorize]` so that their friends can see their progress.
5. An admin can turn preview mode on with `POST /api/Profile/TogglePreviewMode` so the ranks, rings, and crosses screens show the warrior experience. The control is rendered for the Admin role.

**End state:** later status calls use that warrior's id.

**Issue:** clearing the selection sets the session user back to empty, and status calls then use the guardian's own id. A ring return with no matching row still returns success. A cross return with no selected warrior returns "Invalid user id." Rank return uses the guardian's own id and does not need the session warrior.

---

## 16. Warrior signs the covenant

1. The first time a warrior loads a page, `WarriorsActionFilter` sends them to `/Dashboard/IntroAndCovenant` until a `SignedCovenant` row exists.
2. They scroll the intro to the bottom and type their name. Sign becomes enabled.
3. `POST /api/Warrior/signcovenant` writes `SignedCovenant`.
4. If a rank requirement exists whose action text is exactly `Read the Warrior's Guild Introduction and sign the Warriors Guild Covenant.`, that requirement is also marked warrior-complete.
5. The browser returns to `/`.

**End state:** the warrior can use the rest of the site. The matching rank step is complete when that exact requirement exists.

**Issue:** the typed name is ignored. The client posts the Knockout observable function (`typedName` without `()`), and `SignCovenant` never reads the `name` argument.

**Issue:** any other wording on that rank requirement means the covenant is stored and the rank step stays open.

---

## 17. Warrior dashboard

1. A warrior (or an admin opening `/Dashboard/Warrior`) sees their name, avatar, verse, hobbies, fact, and favorite movie.
2. The page loads the current rank, pinned rings, pinned crosses, and completed rings and crosses.

**End state:** a read of that warrior's progress. Nothing is saved.

---

## 18. Warrior completes rank requirements and requests promotion

Ranks are sequential. A requirement can be checked off, or it can require a file, a ring, or a cross. Progress is approved in milestones of 33%, 66%, and 100%. 100% is treated as a Round Table request. Anything lower is a promotion request.

1. Warrior opens `/Ranks` and a rank whose earlier ranks are already complete.
2. They mark a requirement complete. `POST /api/RankStatus/RecordCompletion` writes a `RankStatus` with `WarriorCompleted` set, using the warrior's own user id.
3. If the requirement needs a file, they upload png, jpg, gif, or pdf to `POST /api/RankStatus/ProofOfCompletion`. The file is stored and the requirement is marked complete in the same request.
4. They can undo a completion that the guardian has not approved yet with `DELETE /api/RankStatus`. That sets `RecalledByWarriorTs` and removes the proof files.
5. They can keep checking requirements until completed percent is within 33 points of the last approved percent. The next check is refused until they request promotion.
6. They submit the rank. `POST /api/RankStatus/SubmitForApproval/{rankId}` writes a `RankApproval` when there is no pending approval and the new percent is 100 or at least 33 points past the last approved milestone. Guardians are emailed. A request short of that milestone returns "You must complete at least 33% more of this rank before requesting approval."
7. They can recall a pending request. `POST /api/RankStatus/{approvalRecordId}/return` while signed in as a Warrior sets `RecalledByWarriorTs`.

**End state:** a pending `RankApproval` for that percent, and an email to each guardian.

**Issue:** the rank screen checks that the warrior picked the required rings and crosses, then posts only the rank id and requirement id. The server code that would save `RankStatusCompletedRing` and `RankStatusCompletedCross` is commented out. Guardian approval still counts those link rows. A linked ring counts only when that warrior has an approved ring that is not returned or recalled. A linked cross counts only when that warrior has an approved cross-level row (`DayId` empty), not a checkpoint day. A requirement that requires a ring or cross and has no required count fails the check. Approval still stops with "All Crosses and Rings must be approved" even after the rings and crosses themselves are approved.

**Issue:** proof download is `GET /api/RankStatus/ProofOfCompletion/{oneUseFileKey}` and it is anonymous. The one-time key is the only check. The same pattern exists for rings.

---

## 19. Guardian reviews a rank promotion

1. The guardian dashboard loads pending rank approvals for the selected warrior.
2. **Approve.** `POST /api/RankStatus/{approvalRecordId}/ApproveProgress` checks the caller is that warrior's guardian, checks linked rings and crosses are approved, sets `GuardianCompleted` on the open requirement rows, and sets `ApprovedAt` on the approval. The warrior can continue to the next milestone, or the rank is finished at 100%.
3. **Return.** The ranks page and the guardian dashboard show Return to Warrior while the request is still pending. The click posts `POST /api/RankStatus/{approvalRecordId}/return` with the reason. The server returns a row only when `ApprovedAt` is set, the row is not already returned or recalled, and the caller is that warrior's guardian. A successful return sets `ReturnedTs`, `ReturnedReason`, and `ReturnedBy`, and emails the warrior. A pending request, or an unrelated caller, returns "Invalid user id." and leaves the row unchanged.

**End state on approve:** the milestone is approved. The warrior can continue, or the rank is finished at 100%.

**Issue:** the Return button is shown for a pending request, and the server accepts a return only after that request has been approved. After approval the button is hidden (`pendingApproval()` is false), so the screen has no control that matches the server's return rule. Warrior recall still uses the same URL and still recalls a pending request.

---

## 20. Guardian completes a guardian-initiated rank requirement

1. On the guardian dashboard, a requirement flagged `initiatedByGuardian` is shown for the warrior's working rank.
2. The guardian marks it complete. The client calls `POST /api/RankStatus/RecordCompletionAsGuardian`.
3. The intended result is a `RankStatus` for that warrior with both the warrior completion and the guardian review set.

**Issue:** the action records the status under the guardian's own user id (`GetMyUserId`), then sets `GuardianCompleted` on that row. The warrior's requirement is unchanged. The dashboard still paints the row complete until the requirements are loaded again.

---

## 21. Admin maintains ranks

1. Admin opens `/Ranks` with preview mode off.
2. They create a rank (`POST /api/Ranks`), edit it (`PUT /api/Ranks/{id}`), edit requirements (`PUT /api/Ranks/{id}/requirements`), reorder (`POST /api/Ranks/Order`), upload an image, or upload a guide.

**End state:** the catalog matches the admin's edits. Warriors see the new order and content.

**Issue:** `DELETE /api/Ranks` loads the rank and returns it. It never calls `DeleteRankAsync`, so the rank stays in the catalog. Ring and cross deletes do remove the row.

---

## 22. Warrior completes a ring and asks for approval

Rings are Silver, Gold, or Platinum. Unlike ranks, any requirement can be checked while no approval is pending. There is no 33% gate.

1. Warrior opens `/Rings` and a ring.
2. They mark each requirement complete with `POST /api/RingStatus/RecordCompletion`.
3. A requirement that needs a file goes through `POST /api/RingStatus/ProofOfCompletion`, which stores the file and marks the requirement complete.
4. They can undo an unapproved requirement with `DELETE /api/RingStatus`.
5. They can pin the ring (`POST /api/Rings/Pin/{id}`) so it shows on the dashboard, and unpin it later.
6. They submit the ring once every requirement's weight is complete. `POST /api/RingStatus/{ringId}/SubmitForApproval` writes a `RingApproval` with `CompletedAt` and emails the guardians. The user id is the session warrior when one is selected, so a guardian who has a child selected submits the ring as that child. A ring under 100% returns "Every requirement must be complete before this ring can be submitted." A second submit while one is pending returns "A pending approval record already exists."

**End state:** the ring is waiting for the guardian. A pinned ring stays on the active pin list until its requirement weight is 100% and a non-returned approval exists. A ring whose requirements sum to zero weight stays at 0% and remains on that list.

---

## 23. Guardian approves or returns a ring

1. Guardian opens the ring, or the pending list `GET /api/RingStatus/PendingApprovals/{userId}`.
2. **Approve.** `POST /api/RingStatus/{approvalRecordId}/ApproveProgress` checks the guardian relationship, sets `GuardianCompleted` on the open requirement rows, and sets `ApprovedAt`.
3. The approved ring becomes available to attach to a rank requirement (`GET /api/RingStatus/Unassigned` lists approved rings not yet used on a rank).
4. **Return.** `POST /api/RingStatus/{approvalRecordId}/return` is supposed to send the ring back with the guardian's reason.

**End state on approve:** the ring is approved and can be used on a rank.

**Issue on return:** the rings screen posts `reason=test` and never sends the text from the return dialog. `RingsProvider.ReturnAsync` also never calls `NotifyWarriorOfReturnedRequest`, so the warrior is not emailed. Rank returns do send that email.

**Issue on return:** the lookup requires the approval's user id to equal the session status user. With the warrior selected, the row is found. Without that selection, the action still returns success and the approval stays pending.

---

## 24. Admin maintains rings

1. Admin creates, edits, reorders, and deletes rings, and edits their requirements.
2. They upload a ring image and a guide.
3. Public ring content is readable from `GET /api/Rings/Public`.

**End state:** the ring catalog matches the admin's edits.

---

## 25. Warrior works a cross day by day

A cross is a set of days plus a summary. A day unlocks at 6:00 a.m. on the day after the previous day was completed. Checkpoint days ask the guardian for a fireside chat.

1. Warrior opens `/Crosses` and a cross. They can pin it for the dashboard.
2. They answer a day's questions and save with `PUT /api/Crosses/{crossId}/day/{dayId}/answers`. That save writes the answers and, when the day has no status yet, inserts `CrossDayStatus` with `CompletedAt` set. Saving answers finishes the day. It does not create a checkpoint approval.
3. They complete the day with `POST /api/CrossStatus/{id}/day/{dayId}/complete`. Every answer must be non-empty. The day status is saved again.
4. When the day is a checkpoint, a `CrossApproval` is created for that day and guardians are emailed that the warrior is ready for a fireside chat.
5. After the checkpoint days are confirmed, they answer the summary and choose Submit for Review. `POST /api/CrossStatus/{id}/complete` stores the summary answers for that warrior only. The cross gets a 100% approval row when that warrior already has at least one approval row and every one of those rows is approved. Guardians are emailed.

**End state:** the cross has a 100% approval row waiting for confirmation.

**Issue:** only a checkpoint day creates an approval row. A cross whose days are all ordinary days never gets one, so Submit for Review saves the answers and returns "The cross cannot be completed until its days are approved." The same message is returned while a checkpoint is still waiting on the guardian. The screen shows that as a failed completion.

**Issue:** the "Edit Answers" button on a finished day only turns on a local editing flag. It does not call the day-return API. The day Return to Warrior button on the crosses page is commented out.

---

## 26. Guardian confirms or returns a cross

1. The guardian dashboard lists pending cross approvals for the warrior.
2. **Confirm a checkpoint.** The crosses page shows Fireside Chat Complete while that day's approval is pending. `POST /api/CrossStatus/{approvalRecordId}/confirmComplete` is Guardian-only. The approval is loaded by id. The caller must be that warrior's guardian. `ApprovedAt` is set on the warrior who owns the row. A missing approval is not found. An unrelated caller gets "Invalid user id."
3. **Confirm the finished cross.** Confirm Completion is shown while the cross is warrior-complete and not yet guardian-reviewed. The same confirm action sets `ApprovedAt` on that pending row.
4. **Return the cross.** Return to Warrior and Recall Request for Review are shown while the cross is warrior-complete and not yet confirmed. Both call `POST /api/CrossStatus/{id}/return`. The action is Guardian-only. The caller must be related to the session warrior. The server returns the most recent approved cross-level row (`DayId` empty, `ApprovedAt` set, not returned, not recalled) and sets `ReturnedTs` and the reason. With no approved row, the API returns "There is no approved cross to return."
5. **Return one day.** `POST /api/CrossStatus/{crossId}/day/{dayId}/return` follows the same approved-row rule, or returns "There is no approved day to return."

**End state on confirm:** the checkpoint or the finished cross has `ApprovedAt` set.

**Issue:** Return and Recall are offered while the request is still pending, and the server returns only a row that is already approved. A warrior who chooses Recall is refused because the action requires the Guardian role. After confirmation the buttons are hidden, so the screen has no control that matches the server's return rule.

**Issue:** the cross return calls send `reason=test`. The reason is not taken from a dialog. Cross returns do not email the warrior.

**Issue:** return looks up the row with the session warrior, so the guardian needs that warrior selected. Confirm uses the warrior id on the approval row and does not need that selection.

---

## 27. Admin maintains crosses

1. Admin creates a cross, edits it, reorders crosses, and deletes one.
2. They edit days and questions, or start from a question template (`GET /api/Crosses/questionsByTemplate/{templateName}`). A fresh database inserts the summary-question template when that template cross has no rows, so new crosses have summary questions to answer.
3. They upload an image and a guide. The guide can be downloaded by a subscriber.
4. Public cross content is readable from `GET /api/Crosses/Public`.

**End state:** the cross catalog, days, and questions match the admin's edits.

---

## 28. Admin maintains price plans

1. Admin opens `/Admin/ManagePriceOptions`.
2. They create a plan. `POST /api/PriceOptions` creates the Stripe product and plan, then stores the `PriceOption`, including add-on guardian and warrior plans.
3. They edit it with `PUT /api/PriceOptions/{id}`.
4. They activate or deactivate it. That updates the Stripe plan state.
5. They can delete a plan.

**End state:** the plan is available on the public and subscription price lists when it is active.

**Issue:** a new plan is created inactive in Stripe (`BillingPlanState` defaults to incomplete, and Stripe `Active` is set only when the state is already Active). It shows on the home page and the subscribe list after Activate. Activate and deactivate write that flag on the Stripe plan. The next list reads `Active` from Stripe, so the public list follows Stripe even though the local `State` assignment is commented out.

**Issue:** get, activate, deactivate, and subscribe all use `GetPriceOption`, which ignores the id and returns the single non-voided option. Those actions only target the plan the admin clicked while one non-voided option exists.

---

## 29. Consent, grants, and device login

These screens are implemented on the guild host. The clients configured today do not send users through them.

1. **Consent.** `/Consent` grants the requested scopes and returns to the client. Every client in `Config.GetClients` has `RequireConsent = false`, so login does not show this page.
2. **Grants.** `/Grants` lists approved clients and revokes one. That page works for a signed-in user who opens it.
3. **Device.** `/Device` captures a user code, confirms it, and shows success. No device-flow client is configured, so nothing in the current app starts this flow.

**End state:** when a request actually reaches these actions, the grant is stored or removed, or the device code is confirmed.

---

## Cross-cutting notes

These sit under several paths above.

- **Active warrior.** Ring review and cross return still use the session warrior. Cross confirm loads the approval by id and checks that the guardian is related to the warrior on that row. Rank approve and rank return find the row by approval id. Rank return also requires that relationship and an approval that is already approved.
- **Return buttons versus the server.** Rank Return to Warrior, and cross Return / Recall, are shown while the request is pending. The current server returns a rank or a cross only after it has been approved. Ring return still targets a pending ring, and the rings screen still sends `reason=test`.
- **Subscription is not enforced.** Paying, cancelling, and the subscriber policy currently leave every signed-in non-admin treated as subscribed. The warrior cap does not follow the plan they paid for.
- **Emails that do fire:** rank promotion request, rank returned to the warrior, ring submission, cross checkpoint and cross completion (fireside chat). Ring returns and cross returns do not email.
- **IdentityServerAspNetIdentity** is a separate stock host with the same quickstart screens. The guild application's own Account, Consent, Device, and Grants controllers are the ones users hit on this site.
