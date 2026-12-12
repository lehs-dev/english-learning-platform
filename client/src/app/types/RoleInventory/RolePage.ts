export type RolePage = {
  items: { id: string; name: string; permissions: string[] }[];
  catalogue: string[];
  page: number;
  hasMore: boolean;
};
