export class ApiError extends Error {
  constructor(
    public status: number,
    message: string,
    public code: string | null = null,
    public existingMode: string | null = null
  ) {
    super(message);
  }
}
