type RouteContext = {
  params: Promise<{ path: string[] }>;
};

async function forward(request: Request, context: RouteContext) {
  const { path } = await context.params;
  const base = process.env.API_BASE_URL ?? "http://localhost:18080";
  const url = new URL(request.url);
  const target = `${base}/api/${path.join("/")}${url.search}`;
  const headers = new Headers();
  const contentType = request.headers.get("content-type");
  if (contentType) {
    headers.set("content-type", contentType);
  }

  const cookie = request.headers.get("cookie");
  if (cookie) {
    headers.set("cookie", cookie);
  }

  const forwarded = request.headers.get("x-forwarded-for");
  if (forwarded) {
    headers.set("x-forwarded-for", forwarded);
  }

  const proto = request.headers.get("x-forwarded-proto");
  if (proto) {
    headers.set("x-forwarded-proto", proto);
  }

  const response = await fetch(target, {
    method: request.method,
    headers,
    body: request.method === "GET" || request.method === "HEAD" ? undefined : await request.text(),
    cache: "no-store",
  });

  const outbound = new Headers();
  outbound.set("content-type", response.headers.get("content-type") ?? "application/json");
  const result = new Response(await response.text(), {
    status: response.status,
    headers: outbound,
  });
  for (const setCookie of response.headers.getSetCookie()) {
    result.headers.append("set-cookie", setCookie);
  }

  return result;
}

export function GET(request: Request, context: RouteContext) {
  return forward(request, context);
}

export function POST(request: Request, context: RouteContext) {
  return forward(request, context);
}
