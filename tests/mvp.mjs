import assert from "node:assert/strict";
// Local Mailpit only. Creates test records and changes the notification recipient.
if (process.env.MVP_LOCAL_SMOKE !== "yes")
  throw Error("Run only against the isolated MVP compose stack");
const url = "http://127.0.0.1:5173/api";
let token;
async function api(path, body, status = 200, method = body ? "POST" : "GET") {
  const form = body instanceof FormData;
  const resp = await fetch(url + path, {
    method,
    headers: {
      ...(token ? { Authorization: "Bearer " + token } : {}),
      ...(form ? {} : { "Content-Type": "application/json" }),
    },
    body: form ? body : JSON.stringify(body),
  });
  const text = await resp.text();
  assert.equal(resp.status, status, path + " " + text.slice(0, 200));
  return text && JSON.parse(text);
}
await api("/requests", undefined, 401);
const login = await api("/auth/login", {
  email: "admin@example.test",
  password: process.env.MVP_ADMIN_PASSWORD,
});
token = login.accessToken;
await api("/auth/me");
await api(
  "/admin/email/recipient",
  { email: "notify@example.test" },
  200,
  "PUT",
);
const data = {
  name: "Тест",
  phone: "+7 (999) 123 45 67",
  privacyConsent: true,
};
await api("/requests/callback", { ...data, privacyConsent: false }, 400);
const ids = [];
const newCount = async () => (await api("/requests/new-count")).count;
const baseline = await newCount();
for (const type of ["callback", "production-visit", "calculation"]) {
  const form = new FormData();
  for (const [k, v] of Object.entries({
    ...data,
    email: "client@example.test",
    direction: "Покраска",
  }))
    form.append(k, v);
  form.append("files", new Blob(["sample"]), "sample.pdf");
  const { id } = await api(
    "/requests/" + type,
    type === "calculation"
      ? form
      : { ...data, visitDate: "2027-01-30", visitTime: "morning" },
    201,
  );
  ids.push(id);
  assert.equal(await newCount(), baseline + 1);
  const path = "/requests/" + id;
  const item = await api(path);
  if (item.email)
    assert.equal(
      await (
        await fetch(url + path + "/files/" + item.files[0].id, {
          headers: { Authorization: "Bearer " + token },
        })
      ).text(),
      "sample",
    );
  await api(
    path + "/status",
    { previous: "New", status: "InProgress" },
    204,
    "PATCH",
  );
  await api(
    path + "/status",
    { previous: "New", status: "Cancelled" },
    409,
    "PATCH",
  );
  assert.equal((await api(path)).status, "InProgress");
  assert.equal(await newCount(), baseline);
  // Let the test notification finish before archiving pauses delivery.
  for (let attempt = 0; attempt < 30 && !(await api(path)).notifiedAt; attempt++)
    await new Promise(resolve => setTimeout(resolve, 500));
  assert.ok((await api(path)).notifiedAt);
  await api(path + "/archive", true, 204, "PUT");
  assert.equal((await api(path)).status, "Cancelled");
  assert.ok(!(await api("/requests")).some((x) => x.id === id));
  assert.ok((await api("/requests?archived=true")).some((x) => x.id === id));
  await api(path + "/reply", { text: "Архив" }, 409);
  await api(path + "/archive", false, 204, "PUT");
  assert.equal((await api(path)).status, "InProgress");
  await api(path + "/status", { previous: "InProgress", status: "Completed" }, 204, "PATCH");
  assert.ok((await api(path)).archivedAt);
  assert.equal((await api(path)).status, "Completed");
  await api(path + "/archive", false, 204, "PUT");
  await api(path + "/status", { previous: "InProgress", status: "Cancelled" }, 204, "PATCH");
  assert.ok((await api(path)).archivedAt);
  assert.equal((await api(path)).status, "Cancelled");
  await api(path + "/archive", false, 204, "PUT");
  const html = "<p><strong>Проверка ответа</strong></p>";
  await api(path + "/reply", { text: "Проверка ответа", html }, 204);
  assert.equal((await api(path)).replyHtml, html);
  await api(path + "/reply", { text: "Повтор" }, 409);
  const updated = await api(path);
  assert.ok(updated.archivedAt);
  assert.equal(updated.status, item.email ? "Answered" : "Called");
  console.log(type, id, updated.status);
}
const renewed = await api("/auth/refresh", {
  refreshToken: login.refreshToken,
});
token = renewed.accessToken;
await api("/requests");

await api("/auth/logout", { refreshToken: renewed.refreshToken });
for (let attempt = 0; attempt < 30; attempt++) {
  const { messages } = await (
    await fetch("http://127.0.0.1:8025/api/v1/messages")
  ).json();
  const delivered = (id, to) =>
    messages.some((m) => m.Subject.includes(id) && m.To[0].Address === to);
  if (
    ids.every((id) => delivered(id, "notify@example.test")) &&
    delivered(ids[2], "client@example.test")
  ) {
    const sent = messages.find(
      (m) =>
        m.Subject.includes(ids[2]) && m.To[0].Address === "client@example.test",
    );
    const email = await (
      await fetch("http://127.0.0.1:8025/api/v1/message/" + sent.ID)
    ).json();
    assert.ok(email.HTML.includes("<strong>Проверка ответа</strong>"));
    console.log("Mailpit accepted all notifications and reply");
    process.exit(0);
  }
  await new Promise((resolve) => setTimeout(resolve, 1000));
}
assert.fail("Mailpit did not receive expected messages");
