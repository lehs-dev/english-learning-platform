export type Account = {
  id: string;
  kind: string;
  activation: string;
  suspended: boolean;
  revision: string;
  epoch: number;
  roleIds: string[];
};
