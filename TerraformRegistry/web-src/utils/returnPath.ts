/**
 * A same-origin path to return to after sign-in, or undefined if the value is
 * not one. Mirrors the server's IsSafeReturnPath: it must start with a single
 * "/", so protocol-relative ("//host") and backslash ("/\host") forms that a
 * browser would treat as another origin are rejected, before and after decoding.
 */
export function safeReturnPath(value: unknown): string | undefined {
  if (typeof value !== "string" || !value.startsWith("/")) return undefined;

  let decoded: string;
  try {
    decoded = decodeURIComponent(value);
  } catch {
    return undefined;
  }

  for (const candidate of [value, decoded]) {
    if (!candidate.startsWith("/") || candidate.startsWith("//") || candidate.startsWith("/\\"))
      return undefined;
  }

  return value;
}

/** Login route that brings the user back to `fullPath` afterwards. */
export function loginRouteFor(fullPath: string) {
  const returnTo = safeReturnPath(fullPath);
  return returnTo && returnTo !== "/"
    ? { path: "/login", query: { returnTo } }
    : { path: "/login" };
}
