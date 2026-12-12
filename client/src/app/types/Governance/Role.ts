export type Role = {
  id: string;
  name: string;
  revision: string;
  archived: boolean;
  editable: boolean;
  permissions: string[];
};
