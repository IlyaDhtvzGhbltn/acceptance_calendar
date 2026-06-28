type AuthRef = {
  getAccessToken: () => string | null;
  refreshTokens: () => Promise<boolean>;
  logout: () => void;
};

let authRef: AuthRef | null = null;

export function setAuthRef(ref: AuthRef) {
  authRef = ref;
}

export function getAuthRef(): AuthRef | null {
  return authRef;
}
